using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Models;
using QMM.App.Import.Abstractions;
using QMM.App.Import.Models;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.Core.Import.Abstractions;
using QMM.Core.Import.Exceptions;
using QMM.Core.Import.Models;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Exceptions;
using QMM.Core.Installation.Models;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;

namespace QMM.App.Import.Services;

/// <summary>
/// <see cref="IModImportWorkflow" /> on the operation guard, the trust notice, <see cref="IImportPreparer" />, the mod
/// picker and <see cref="IModInstaller" />. An archive or a mod that fails doesn't stop the others; the failures and
/// the installer's warnings are shown together at the end,
/// through <see cref="IImportOutcomeReporter" />. The staging folder is deleted on success, failure and cancellation.
/// </summary>
public sealed class ModImportWorkflow : IModImportWorkflow
{
    private readonly IOperationGuard _guard;
    private readonly ITrustNotice _trustNotice;
    private readonly IOperationTracker _tracker;
    private readonly IImportPreparer _preparer;
    private readonly IModRootSelector _selector;
    private readonly IModInstaller _installer;
    private readonly IStagingArea _staging;
    private readonly IImportOutcomeReporter _reporter;
    private readonly ILogger<ModImportWorkflow> _logger;

    public ModImportWorkflow(
        IOperationGuard guard,
        ITrustNotice trustNotice,
        IOperationTracker tracker,
        IImportPreparer preparer,
        IModRootSelector selector,
        IModInstaller installer,
        IStagingArea staging,
        IImportOutcomeReporter reporter,
        ILogger<ModImportWorkflow> logger)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(trustNotice);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(preparer);
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(installer);
        ArgumentNullException.ThrowIfNull(staging);
        ArgumentNullException.ThrowIfNull(reporter);
        ArgumentNullException.ThrowIfNull(logger);
        _guard = guard;
        _trustNotice = trustNotice;
        _tracker = tracker;
        _preparer = preparer;
        _selector = selector;
        _installer = installer;
        _staging = staging;
        _reporter = reporter;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<bool> ImportArchivesAsync(IReadOnlyList<string> archivePaths, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(archivePaths);
        return RunAsync(
            [.. archivePaths.Select(path => Item(path, token => _preparer.PrepareArchiveAsync(path, token)))],
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> ImportFolderAsync(string folderPath, CancellationToken cancellationToken = default) =>
        RunAsync([Item(folderPath, token => _preparer.PrepareFolderAsync(folderPath, token))], cancellationToken);

    /// <inheritdoc />
    public Task<bool> ImportDroppedAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return RunAsync([.. paths.Select(path => Item(path, token => _preparer.PrepareAsync(path, token)))], cancellationToken);
    }

    private static PendingImport Item(string path, Func<CancellationToken, Task<ImportPackage>> prepare)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return new PendingImport(Path.GetFileName(Path.TrimEndingDirectorySeparator(path)), prepare);
    }

    // The guard and the trust notice ask once for the whole set; each item reports nothing until the last is done.
    private async Task<bool> RunAsync(IReadOnlyList<PendingImport> items, CancellationToken cancellationToken)
    {
        if (items.Count == 0
            || await _guard.EnsureAsync(Operation.Install, cancellationToken) != GuardDecision.Proceed
            || !await _trustNotice.AcknowledgeAsync(cancellationToken))
        {
            return false;
        }

        var outcomes = new List<ImportOutcome>(items.Count);
        foreach (var item in items)
        {
            outcomes.Add(await ImportOneAsync(item.Name, item.Prepare, cancellationToken));
        }

        await _reporter.ReportAsync(outcomes);
        return outcomes.Any(outcome => outcome is ImportFinished { Installed.Count: > 0 });
    }

    private async Task<ImportOutcome> ImportOneAsync(
        string name,
        Func<CancellationToken, Task<ImportPackage>> prepare,
        CancellationToken cancellationToken)
    {
        ImportPackage package;
        try
        {
            using (_tracker.Begin($"Importing {name}"))
            {
                package = await prepare(cancellationToken);
            }
        }
        catch (ModImportException exception)
        {
            // Reported after the tracked step ended, so the busy indicator doesn't run while the error waits for the user.
            _logger.LogError(exception, "Couldn't import {ImportName}", name);
            return new ImportFailed(name, exception.Message);
        }

        try
        {
            var selected = await _selector.SelectAsync(package);
            if (selected.Count == 0)
            {
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Cancelled importing {ImportName}: no mod selected", name);
                }

                return new ImportSkipped(name);
            }

            return await InstallAsync(name, package, selected, cancellationToken);
        }
        finally
        {
            await _staging.DeleteFolderAsync(package.StagingFolder);
        }
    }

    private async Task<ImportFinished> InstallAsync(
        string name,
        ImportPackage package,
        IReadOnlyList<FoundModRoot> selected,
        CancellationToken cancellationToken)
    {
        var installed = new List<string>();
        var failures = new List<BatchFailure>();
        var warnings = new List<string>();
        foreach (var root in selected)
        {
            var label = root.UniqueModName ?? root.RelativePath;
            using (_tracker.Begin($"Installing {label}"))
            {
                try
                {
                    // The mod of a QMM backup keeps its recorded Workshop or GitHub source; any other mod is an archive mod.
                    var result = await _installer.InstallAsync(package.SourceFor(root), cancellationToken);
                    if (result.Status == ModInstallStatus.Installed)
                    {
                        installed.Add(label);
                        warnings.AddRange(result.Warnings);
                    }
                }
                catch (ModInstallException exception)
                {
                    _logger.LogError(exception, "Couldn't install {ModRoot} from {ImportName}", label, package.Name);
                    failures.Add(new BatchFailure(label, exception.Message));
                }
            }
        }

        return new ImportFinished(name, selected.Count, installed, failures, warnings);
    }

    private sealed record PendingImport(string Name, Func<CancellationToken, Task<ImportPackage>> Prepare);
}