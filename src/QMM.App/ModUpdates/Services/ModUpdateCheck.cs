using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.ModUpdates.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.App.Shell.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;
using QMM.Core.Operations.Abstractions;

namespace QMM.App.ModUpdates.Services;

/// <summary>
/// <see cref="IModUpdateCheck" /> on a fresh library scan, <see cref="IModUpdateChecker" /> and
/// <see cref="IModUpdateStatusCache" />. Register it as a singleton: it remembers the startup note it showed.
/// </summary>
public sealed class ModUpdateCheck : IModUpdateCheck
{
    /// <summary>
    /// The title of the error shown when a check from the menu fails.
    /// </summary>
    public const string CheckFailedTitle = "Can't check for mod updates";

    /// <summary>
    /// The start of the status-bar note shown when the startup check fails.
    /// </summary>
    public const string StartupNotePrefix = "Couldn't check for mod updates: ";

    private string? _startupNote;

    private readonly IOperationTracker _tracker;
    private readonly ILibraryLoader _loader;
    private readonly IModUpdateChecker _checker;
    private readonly IModUpdateStatusCache _statusCache;
    private readonly IDialogService _dialogs;
    private readonly IStatusNotes _notes;
    private readonly ILogger<ModUpdateCheck> _logger;

    public ModUpdateCheck(
        IOperationTracker tracker,
        ILibraryLoader loader,
        IModUpdateChecker checker,
        IModUpdateStatusCache statusCache,
        IDialogService dialogs,
        IStatusNotes notes,
        ILogger<ModUpdateCheck> logger)
    {
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(checker);
        ArgumentNullException.ThrowIfNull(statusCache);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(logger);
        _tracker = tracker;
        _loader = loader;
        _checker = checker;
        _statusCache = statusCache;
        _dialogs = dialogs;
        _notes = notes;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModUpdateCheckResult?> CheckAsync(CheckTrigger trigger, IProgress<string>? progress, CancellationToken cancellationToken)
    {
        var result = await RunAsync(
            async () => (await _loader.LoadAsync(cancellationToken)).Mods,
            trigger,
            progress,
            cancellationToken);

        // Only a check of every mod shows that the startup check's failure is over.
        if (result is { Errors.Count: 0 } && _startupNote is not null)
        {
            _notes.Remove(_startupNote);
            _startupNote = null;
        }

        return result;
    }

    /// <inheritdoc />
    public Task<ModUpdateCheckResult?> CheckModsAsync(
        IReadOnlyList<InstalledMod> mods,
        CheckTrigger trigger,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(mods);
        return RunAsync(() => Task.FromResult(mods), trigger, progress, cancellationToken);
    }

    private async Task<ModUpdateCheckResult?> RunAsync(
        Func<Task<IReadOnlyList<InstalledMod>>> modsToCheck,
        CheckTrigger trigger,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        ModUpdateCheckResult result;
        try
        {
            using (_tracker.Begin("Checking for mod updates"))
            {
                progress?.Report("Checking for mod updates");
                var mods = await modsToCheck();
                result = await _checker.CheckAsync(mods, cancellationToken);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Couldn't check for mod updates");
            await ReportErrorsAsync(trigger, [exception.Message]);
            return null;
        }
        finally
        {
            progress?.Report(string.Empty);
        }

        _statusCache.Apply(result);
        if (result.Errors.Count > 0)
        {
            await ReportErrorsAsync(trigger, result.Errors);
        }

        return result;
    }

    // Startup failures are quiet: a status-bar note (the details are logged). Menu failures show a dialog.
    private async Task ReportErrorsAsync(CheckTrigger trigger, IReadOnlyList<string> errors)
    {
        if (trigger == CheckTrigger.Menu)
        {
            await _dialogs.ShowErrorAsync(CheckFailedTitle, string.Join(DialogTexts.Paragraph, errors));
            return;
        }

        if (_startupNote is not null)
        {
            _notes.Remove(_startupNote);
        }

        _startupNote = StartupNotePrefix + errors[0]
            + (errors.Count > 1 ? string.Create(CultureInfo.CurrentCulture, $" (and {errors.Count - 1} more)") : string.Empty);
        _notes.Add(_startupNote);
    }
}