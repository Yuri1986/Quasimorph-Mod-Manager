using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.Abstractions;
using QMM.App.ModUpdates.Abstractions;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Shell.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;

namespace QMM.App.ModUpdates.Services;

/// <summary>
/// <see cref="IModUpdateWorkflow" /> on a fresh library scan, <see cref="IModUpdateChecker" />,
/// <see cref="IModUpdatePrompt" /> and <see cref="IModUpdater" />, with each mod being updated shown as a tile of the
/// download strip (<see cref="IUpdateStrip" />). Register it as a singleton: it remembers whether a
/// command is running and which startup note it showed.
/// </summary>
public sealed class ModUpdateWorkflow : IModUpdateWorkflow
{
    /// <summary>
    /// The title of the error shown when a check from the menu fails.
    /// </summary>
    public const string CheckFailedTitle = "Can't check for mod updates";

    /// <summary>
    /// The title of the message shown when nothing is outdated.
    /// </summary>
    public const string UpToDateTitle = "Mod updates";

    /// <summary>
    /// The message shown when nothing is outdated.
    /// </summary>
    public const string UpToDateMessage = "All mods are up to date.";

    /// <summary>
    /// The start of the status-bar note shown when the startup check fails.
    /// </summary>
    public const string StartupNotePrefix = "Couldn't check for mod updates: ";

    /// <summary>
    /// The title of the summary shown when updates failed or the installer has warnings.
    /// </summary>
    public const string UpdateSummaryTitle = "Mod updates finished";

    /// <summary>
    /// The title of the Sync all unknown question and messages.
    /// </summary>
    public const string SyncTitle = "Sync all unknown";

    private static readonly string Paragraph = Environment.NewLine + Environment.NewLine;

    private bool _running;
    private string? _startupNote;

    private readonly IOperationGuard _guard;
    private readonly IOperationPreflight _preflight;
    private readonly IOperationTracker _tracker;
    private readonly ILibraryLoader _loader;
    private readonly IModUpdateChecker _checker;
    private readonly IModUpdateStatusCache _statusCache;
    private readonly IModUpdater _updater;
    private readonly IUpdateStrip _strip;
    private readonly IModUpdatePrompt _prompt;
    private readonly IDialogService _dialogs;
    private readonly IStatusNotes _notes;
    private readonly ILibraryRefreshRequests _libraryRefresh;
    private readonly ILogger<ModUpdateWorkflow> _logger;

    public ModUpdateWorkflow(
        IOperationGuard guard,
        IOperationPreflight preflight,
        IOperationTracker tracker,
        ILibraryLoader loader,
        IModUpdateChecker checker,
        IModUpdateStatusCache statusCache,
        IModUpdater updater,
        IUpdateStrip strip,
        IModUpdatePrompt prompt,
        IDialogService dialogs,
        IStatusNotes notes,
        ILibraryRefreshRequests libraryRefresh,
        ILogger<ModUpdateWorkflow> logger)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(preflight);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(checker);
        ArgumentNullException.ThrowIfNull(statusCache);
        ArgumentNullException.ThrowIfNull(updater);
        ArgumentNullException.ThrowIfNull(strip);
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(libraryRefresh);
        ArgumentNullException.ThrowIfNull(logger);
        _guard = guard;
        _preflight = preflight;
        _tracker = tracker;
        _loader = loader;
        _checker = checker;
        _statusCache = statusCache;
        _updater = updater;
        _strip = strip;
        _prompt = prompt;
        _dialogs = dialogs;
        _notes = notes;
        _libraryRefresh = libraryRefresh;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task CheckOnStartupAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default) =>
        RunExclusiveAsync(async () =>
        {
            var check = await _preflight.CheckAsync(Operation.CheckForModUpdates, cancellationToken);
            if (!check.CanStart)
            {
                _logger.LogInformation("Skipped the startup mod update check: its settings are invalid");
                return;
            }

            var result = await CheckCoreAsync(loud: false, progress, cancellationToken);
            if (result is { Updates.Count: > 0 })
            {
                await PromptAndUpdateAsync(result.Updates, progress, cancellationToken);
            }
        });

    /// <inheritdoc />
    public Task CheckAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default) =>
        RunExclusiveAsync(async () =>
        {
            if (await _guard.EnsureAsync(Operation.CheckForModUpdates, cancellationToken) != GuardDecision.Proceed)
            {
                return;
            }

            var result = await CheckCoreAsync(loud: true, progress, cancellationToken);
            if (result is null)
            {
                return;
            }

            if (result.Updates.Count > 0)
            {
                await PromptAndUpdateAsync(result.Updates, progress, cancellationToken);
            }
            else if (result.Errors.Count == 0)
            {
                await _dialogs.ShowMessageAsync(UpToDateTitle, UpToDateMessage);
            }
        });

    /// <inheritdoc />
    public Task UpdateAllAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default) =>
        RunExclusiveAsync(async () =>
        {
            // The Update operation needs everything the check needs, and the game closed.
            if (await _guard.EnsureAsync(Operation.Update, cancellationToken) != GuardDecision.Proceed)
            {
                return;
            }

            var result = await CheckCoreAsync(loud: true, progress, cancellationToken);
            if (result is null)
            {
                return;
            }

            if (result.Updates.Count > 0)
            {
                await RunUpdateAsync([.. result.Updates.Select(update => update.Mod)], "Updating mods", progress, cancellationToken);
            }
            else if (result.Errors.Count == 0)
            {
                await _dialogs.ShowMessageAsync(UpToDateTitle, UpToDateMessage);
            }
        });

    /// <inheritdoc />
    public Task UpdateAsync(IReadOnlyList<InstalledMod> mods, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);
        return RunExclusiveAsync(() => GuardedUpdateAsync(Operation.Update, mods, "Updating mods", progress, cancellationToken));
    }

    /// <inheritdoc />
    public Task SyncAsync(IReadOnlyList<InstalledMod> mods, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);
        return RunExclusiveAsync(() => GuardedUpdateAsync(Operation.SyncUnknown, mods, "Syncing mods", progress, cancellationToken));
    }

    /// <inheritdoc />
    public Task SyncAllUnknownAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default) =>
        RunExclusiveAsync(async () =>
        {
            if (await _guard.EnsureAsync(Operation.SyncUnknown, cancellationToken) != GuardDecision.Proceed)
            {
                return;
            }

            LibrarySnapshot snapshot;
            try
            {
                snapshot = await _loader.LoadAsync(cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogError(exception, "Couldn't scan the mods folder before syncing");
                await _dialogs.ShowErrorAsync(SyncTitle, exception.Message, ["Close"]);
                return;
            }

            var unknown = snapshot.Mods
                .Where(mod => mod.Source is WorkshopModSource && mod.State?.TimeUpdated is null)
                .ToList();
            if (unknown.Count == 0)
            {
                await _dialogs.ShowMessageAsync(SyncTitle, "No mod has an unknown baseline.");
                return;
            }

            var message = string.Create(
                CultureInfo.CurrentCulture,
                $"{unknown.Count} Workshop mods have an unknown baseline. Sync downloads each from the Workshop again and reinstalls it into its folder (keeping your config files), so QMM knows which version is installed.");
            if (await _dialogs.ConfirmAsync(SyncTitle, message, "Sync", "Cancel"))
            {
                await RunUpdateAsync(unknown, "Syncing mods", progress, cancellationToken);
            }
        });

    // Commands from the menu, the rows and the startup check don't overlap: a second one returns at once.
    private async Task RunExclusiveAsync(Func<Task> command)
    {
        if (_running)
        {
            _logger.LogInformation("A mod update command is already running; the new one was ignored");
            return;
        }

        _running = true;
        try
        {
            await command();
        }
        finally
        {
            _running = false;
        }
    }

    // Scans, checks and remembers the versions for the library. Returns null when the scan failed.
    private async Task<ModUpdateCheckResult?> CheckCoreAsync(bool loud, IProgress<string>? progress, CancellationToken cancellationToken)
    {
        ModUpdateCheckResult result;
        try
        {
            using (_tracker.Begin("Checking for mod updates"))
            {
                progress?.Report("Checking for mod updates");
                var snapshot = await _loader.LoadAsync(cancellationToken);
                result = await _checker.CheckAsync(snapshot.Mods, cancellationToken);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Couldn't check for mod updates");
            await ReportCheckErrorsAsync(loud, [exception.Message]);
            return null;
        }
        finally
        {
            progress?.Report(string.Empty);
        }

        _statusCache.Apply(result);
        if (result.Errors.Count > 0)
        {
            await ReportCheckErrorsAsync(loud, result.Errors);
        }
        else if (_startupNote is not null)
        {
            _notes.Remove(_startupNote);
            _startupNote = null;
        }

        return result;
    }

    // Startup failures are quiet: a status-bar note (the details are logged). Menu failures show a dialog.
    private async Task ReportCheckErrorsAsync(bool loud, IReadOnlyList<string> errors)
    {
        if (loud)
        {
            await _dialogs.ShowErrorAsync(CheckFailedTitle, string.Join(Paragraph, errors), ["Close"]);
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

    private async Task PromptAndUpdateAsync(
        IReadOnlyList<ModUpdateCandidate> updates,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var chosen = await _prompt.ChooseAsync(updates);
        if (chosen.Count > 0)
        {
            await GuardedUpdateAsync(Operation.Update, [.. chosen.Select(update => update.Mod)], "Updating mods", progress, cancellationToken);
        }
    }

    private async Task GuardedUpdateAsync(
        Operation operation,
        IReadOnlyList<InstalledMod> mods,
        string activity,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        if (mods.Count > 0 && await _guard.EnsureAsync(operation, cancellationToken) == GuardDecision.Proceed)
        {
            await RunUpdateAsync(mods, activity, progress, cancellationToken);
        }
    }

    private async Task RunUpdateAsync(
        IReadOnlyList<InstalledMod> mods,
        string activity,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        ModUpdateResult result;
        try
        {
            using (_tracker.Begin(activity))
            {
                result = await _updater.UpdateAsync(mods, progress, _strip, cancellationToken);
            }
        }
        finally
        {
            progress?.Report(string.Empty);
            _strip.Clear();
        }

        if (result.Updated.Count > 0)
        {
            _libraryRefresh.Request();
        }

        await ReportUpdateAsync(result);
    }

    private async Task ReportUpdateAsync(ModUpdateResult result)
    {
        if (result.Failures.Count > 0)
        {
            var failures = string.Join(Paragraph, result.Failures.Select(failure => $"{failure.Title}: {failure.Error}"));
            var text = result.Updated.Count == 0
                ? failures
                : string.Create(
                    CultureInfo.CurrentCulture,
                    $"Updated {result.Updated.Count} of {result.Updated.Count + result.Failures.Count + result.Cancelled.Count} mods. These failed and keep their old version:{Paragraph}{failures}");
            if (result.Warnings.Count > 0)
            {
                text += Paragraph + string.Join(Paragraph, result.Warnings);
            }

            await _dialogs.ShowErrorAsync(result.Updated.Count == 0 ? "Mod update failed" : UpdateSummaryTitle, text, ["Close"]);
        }
        else if (result.Warnings.Count > 0)
        {
            await _dialogs.ShowMessageAsync(UpdateSummaryTitle, string.Join(Paragraph, result.Warnings));
        }
    }
}