using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Library.Abstractions;
using QMM.App.ModBackups.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModBackups.Abstractions;
using QMM.Core.ModBackups.Exceptions;
using QMM.Core.Operations.Abstractions;

namespace QMM.App.ModBackups.Services;

/// <summary>
/// <see cref="IModBackupWorkflow" /> on the file pickers, <see cref="IModBackupWriter" />,
/// <see cref="IModBackupFileNamer" /> and the batch report. Mods are named with <see cref="IModLabelFormatter.FormatTitle" />,
/// like in the library and the removal dialogs. Each backup runs as a tracked step, so the status bar
/// shows it.
/// </summary>
public sealed class ModBackupWorkflow : IModBackupWorkflow
{
    /// <summary>
    /// The title of the error shown when no backup could be written.
    /// </summary>
    public const string ErrorTitle = "Can't back up mods";

    /// <summary>
    /// The title of the message shown when backups were written.
    /// </summary>
    public const string SummaryTitle = "Backup finished";

    /// <summary>
    /// The file types the save picker offers.
    /// </summary>
    public static readonly IReadOnlyList<FilePickerFilter> ZipFilters = [new FilePickerFilter("Zip archives (.zip)", ["*.zip"])];

    private readonly IFilePickerService _pickers;
    private readonly IModBackupWriter _writer;
    private readonly IModBackupFileNamer _namer;
    private readonly IOperationTracker _tracker;
    private readonly IDialogService _dialogs;
    private readonly IBatchResultReporter _reporter;
    private readonly IShortListFormatter _shortList;
    private readonly IModLabelFormatter _labels;
    private readonly ILogger<ModBackupWorkflow> _logger;

    public ModBackupWorkflow(
        IFilePickerService pickers,
        IModBackupWriter writer,
        IModBackupFileNamer namer,
        IOperationTracker tracker,
        IDialogService dialogs,
        IBatchResultReporter reporter,
        IShortListFormatter shortList,
        IModLabelFormatter labels,
        ILogger<ModBackupWorkflow> logger)
    {
        ArgumentNullException.ThrowIfNull(pickers);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(namer);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(reporter);
        ArgumentNullException.ThrowIfNull(shortList);
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(logger);
        _pickers = pickers;
        _writer = writer;
        _namer = namer;
        _tracker = tracker;
        _dialogs = dialogs;
        _reporter = reporter;
        _shortList = shortList;
        _labels = labels;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<int> BackUpAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);

        var backupable = mods.Where(mod => mod.UniqueModName is not null).ToList();
        var skipped = mods.Where(mod => mod.UniqueModName is null).Select(mod => mod.Folder).ToList();
        if (backupable.Count == 0)
        {
            if (mods.Count > 0)
            {
                await _dialogs.ShowErrorAsync(
                    ErrorTitle,
                    string.Join(
                        Environment.NewLine,
                        ["Only mods with a valid modmanifest.json can be backed up. These have none:", .. _shortList.Lines(skipped)]));
            }

            return 0;
        }

        return mods.Count == 1
            ? await BackUpOneAsync(backupable[0], cancellationToken)
            : await BackUpManyAsync(backupable, skipped, cancellationToken);
    }

    private async Task<int> BackUpOneAsync(InstalledMod mod, CancellationToken cancellationToken)
    {
        var title = _labels.FormatTitle(mod);
        if (await _pickers.SaveFileAsync($"Back up {title}", _namer.DefaultName(mod), ZipFilters) is not { } path)
        {
            return 0;
        }

        try
        {
            using (_tracker.Begin($"Backing up {title}"))
            {
                await _writer.WriteAsync(mod, path, cancellationToken);
            }
        }
        catch (ModBackupException exception)
        {
            // Shown after the tracked step ended, so the busy indicator doesn't run while the error waits for the user.
            _logger.LogError(exception, "Couldn't back up {ModFolder}", mod.Folder);
            await _dialogs.ShowErrorAsync(ErrorTitle, exception.Message);
            return 0;
        }

        await _dialogs.ShowMessageAsync(SummaryTitle, $"Saved the backup of {title} to {path}.");
        return 1;
    }

    private async Task<int> BackUpManyAsync(
        List<InstalledMod> mods,
        List<string> skipped,
        CancellationToken cancellationToken)
    {
        if (await _pickers.PickFolderAsync("Choose a folder for the backups") is not { } folder)
        {
            return 0;
        }

        var written = 0;
        var failures = new List<BatchFailure>();
        for (var index = 0; index < mods.Count; index++)
        {
            var mod = mods[index];
            var title = _labels.FormatTitle(mod);
            using (_tracker.Begin(string.Create(
                CultureInfo.CurrentCulture,
                $"Backing up {title} ({index + 1} of {mods.Count})")))
            {
                try
                {
                    // Named just before writing, so a backup written earlier in the batch already takes its name.
                    await _writer.WriteAsync(mod, _namer.FreePath(folder, mod), cancellationToken);
                    written++;
                }
                catch (Exception exception) when (exception is ModBackupException or IOException)
                {
                    _logger.LogError(exception, "Couldn't back up {ModFolder}", mod.Folder);
                    failures.Add(new BatchFailure(title, exception.Message));
                }
            }
        }

        string? skippedText = skipped.Count == 0
            ? null
            : string.Join(
                Environment.NewLine,
                ["Left out, because they have no valid modmanifest.json:", .. _shortList.Lines(skipped)]);
        if (failures.Count == 0)
        {
            var done = $"Backed up {Mods(written)} to {folder}.";
            await _dialogs.ShowMessageAsync(
                SummaryTitle,
                skippedText is null ? done : done + DialogTexts.Paragraph + skippedText);
        }
        else
        {
            await _reporter.ReportAsync(new BatchReport(
                written,
                string.Create(CultureInfo.CurrentCulture, $"Backed up {written} of {Mods(mods.Count)} to {folder}. These failed:"),
                ErrorTitle,
                SummaryTitle,
                failures,
                skippedText is null ? [] : [skippedText]));
        }

        return written;
    }

    private static string Mods(int count) =>
        count == 1 ? "1 mod" : string.Create(CultureInfo.CurrentCulture, $"{count} mods");
}