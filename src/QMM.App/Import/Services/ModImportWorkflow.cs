using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Import.Abstractions;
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
/// picker and <see cref="IModInstaller" />. A mod that fails doesn't stop the others; the failures and the installer's
/// warnings are shown together at the end. The staging folder is deleted on success, failure and cancellation.
/// </summary>
public sealed class ModImportWorkflow : IModImportWorkflow
{
    /// <summary>
    /// The title of the error shown when nothing could be imported.
    /// </summary>
    public const string ErrorTitle = "Can't import mods";

    /// <summary>
    /// The title of the summary shown when some mods failed or the installer has warnings.
    /// </summary>
    public const string SummaryTitle = "Import finished";

    private readonly IOperationGuard _guard;
    private readonly ITrustNotice _trustNotice;
    private readonly IOperationTracker _tracker;
    private readonly IImportPreparer _preparer;
    private readonly IModRootSelector _selector;
    private readonly IModInstaller _installer;
    private readonly IStagingArea _staging;
    private readonly IDialogService _dialogs;
    private readonly IBatchResultReporter _reporter;
    private readonly ILogger<ModImportWorkflow> _logger;

    public ModImportWorkflow(
        IOperationGuard guard,
        ITrustNotice trustNotice,
        IOperationTracker tracker,
        IImportPreparer preparer,
        IModRootSelector selector,
        IModInstaller installer,
        IStagingArea staging,
        IDialogService dialogs,
        IBatchResultReporter reporter,
        ILogger<ModImportWorkflow> logger)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(trustNotice);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(preparer);
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(installer);
        ArgumentNullException.ThrowIfNull(staging);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(reporter);
        ArgumentNullException.ThrowIfNull(logger);
        _guard = guard;
        _trustNotice = trustNotice;
        _tracker = tracker;
        _preparer = preparer;
        _selector = selector;
        _installer = installer;
        _staging = staging;
        _dialogs = dialogs;
        _reporter = reporter;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<bool> ImportArchiveAsync(string archivePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archivePath);
        return RunAsync(Path.GetFileName(archivePath), token => _preparer.PrepareArchiveAsync(archivePath, token), cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> ImportFolderAsync(string folderPath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folderPath);
        return RunAsync(
            Path.GetFileName(Path.TrimEndingDirectorySeparator(folderPath)),
            token => _preparer.PrepareFolderAsync(folderPath, token),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> ImportDroppedAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return RunAsync(
            Path.GetFileName(Path.TrimEndingDirectorySeparator(path)),
            token => _preparer.PrepareAsync(path, token),
            cancellationToken);
    }

    private async Task<bool> RunAsync(
        string name,
        Func<CancellationToken, Task<ImportPackage>> prepare,
        CancellationToken cancellationToken)
    {
        if (await _guard.EnsureAsync(Operation.Install, cancellationToken) != GuardDecision.Proceed
            || !await _trustNotice.AcknowledgeAsync(cancellationToken))
        {
            return false;
        }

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
            // Shown after the tracked step ended, so the busy indicator doesn't run while the error waits for the user.
            _logger.LogError(exception, "Couldn't import {ImportName}", name);
            await _dialogs.ShowErrorAsync(ErrorTitle, exception.Message);
            return false;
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

                return false;
            }

            return await InstallAsync(package, selected, cancellationToken);
        }
        finally
        {
            await _staging.DeleteFolderAsync(package.StagingFolder);
        }
    }

    private async Task<bool> InstallAsync(
        ImportPackage package,
        IReadOnlyList<FoundModRoot> selected,
        CancellationToken cancellationToken)
    {
        var installed = 0;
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
                        installed++;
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

        await _reporter.ReportAsync(new BatchReport(
            installed,
            $"Installed {installed} of {selected.Count} mods. These failed:",
            ErrorTitle,
            SummaryTitle,
            failures,
            warnings));

        return installed > 0;
    }
}