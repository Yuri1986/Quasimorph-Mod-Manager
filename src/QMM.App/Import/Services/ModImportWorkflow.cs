using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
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

    private static readonly string Paragraph = Environment.NewLine + Environment.NewLine;

    private readonly IOperationGuard _guard;
    private readonly ITrustNotice _trustNotice;
    private readonly IOperationTracker _tracker;
    private readonly IImportPreparer _preparer;
    private readonly IModRootSelector _selector;
    private readonly IModInstaller _installer;
    private readonly IStagingArea _staging;
    private readonly IDialogService _dialogs;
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
        ArgumentNullException.ThrowIfNull(logger);
        _guard = guard;
        _trustNotice = trustNotice;
        _tracker = tracker;
        _preparer = preparer;
        _selector = selector;
        _installer = installer;
        _staging = staging;
        _dialogs = dialogs;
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
        using (_tracker.Begin($"Importing {name}"))
        {
            try
            {
                package = await prepare(cancellationToken);
            }
            catch (ModImportException exception)
            {
                _logger.LogError(exception, "Couldn't import {ImportName}", name);
                await _dialogs.ShowErrorAsync(ErrorTitle, exception.Message, ["Close"]);
                return false;
            }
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
            _staging.DeleteFolder(package.StagingFolder);
        }
    }

    private async Task<bool> InstallAsync(
        ImportPackage package,
        IReadOnlyList<FoundModRoot> selected,
        CancellationToken cancellationToken)
    {
        var installed = 0;
        var failures = new List<string>();
        var warnings = new List<string>();
        foreach (var root in selected)
        {
            var label = root.UniqueModName ?? root.RelativePath;
            using (_tracker.Begin($"Installing {label}"))
            {
                try
                {
                    var result = await _installer.InstallAsync(new ImportedModSource(root.Path, package.Source), cancellationToken);
                    if (result.Status == ModInstallStatus.Installed)
                    {
                        installed++;
                        warnings.AddRange(result.Warnings);
                    }
                }
                catch (ModInstallException exception)
                {
                    _logger.LogError(exception, "Couldn't install {ModRoot} from {ImportName}", label, package.Name);
                    failures.Add($"{label}: {exception.Message}");
                }
            }
        }

        if (failures.Count > 0)
        {
            var text = installed == 0
                ? string.Join(Paragraph, failures)
                : $"Installed {installed} of {selected.Count} mods. These failed:{Paragraph}{string.Join(Paragraph, failures)}";
            if (warnings.Count > 0)
            {
                text += Paragraph + string.Join(Paragraph, warnings);
            }

            await _dialogs.ShowErrorAsync(installed == 0 ? ErrorTitle : SummaryTitle, text, ["Close"]);
        }
        else if (warnings.Count > 0)
        {
            await _dialogs.ShowMessageAsync(SummaryTitle, string.Join(Paragraph, warnings));
        }

        return installed > 0;
    }
}