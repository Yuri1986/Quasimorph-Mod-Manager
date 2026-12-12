using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Lifetime.Abstractions;
using QMM.App.SelfUpdate.Abstractions;
using QMM.App.SelfUpdate.ViewModels;
using QMM.App.Shell.Abstractions;
using QMM.App.Shell.Models;
using QMM.App.Startup.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.Core.Operations.Abstractions;
using QMM.Core.SelfUpdate.Abstractions;
using QMM.Core.SelfUpdate.Models;
using QMM.Core.Settings.Models;
using QMM.Core.Versioning.Abstractions;

namespace QMM.App.SelfUpdate.Services;

/// <summary>
/// The QMM update check and prompt (spec "QMM self-update" and "Startup sequence", step 2), at startup
/// (<see cref="IStartupSelfUpdateCheck" />, quiet failures) and from Help → Check for QMM updates
/// (<see cref="ISelfUpdateWorkflow" />, failures in a dialog). "Update now" runs as an operation, so nothing else starts
/// meanwhile; a restart shuts QMM down normally and Velopack applies the update. The update channel is the setting as
/// it is (<see cref="IUpdateChannelPolicy" /> has the fallbacks). Register it as a singleton: it
/// remembers whether a check runs (through its own <see cref="IExclusiveGate" />) and which startup note it showed.
/// </summary>
public sealed class SelfUpdateWorkflow : IStartupSelfUpdateCheck, ISelfUpdateWorkflow
{
    /// <summary>
    /// The title of the messages and errors of a check.
    /// </summary>
    public const string Title = "QMM updates";

    /// <summary>
    /// The title of the error shown when a check from the menu fails.
    /// </summary>
    public const string CheckFailedTitle = "Can't check for QMM updates";

    /// <summary>
    /// The start of the status-bar note shown when the startup check fails.
    /// </summary>
    public const string StartupNotePrefix = "Couldn't check for QMM updates: ";

    /// <summary>
    /// The name QMM's own update runs under in the operation tracker.
    /// </summary>
    public const string OperationName = "Updating QMM";

    private string? _startupNote;

    private readonly ISelfUpdateService _service;
    private readonly IOperationTracker _tracker;
    private readonly IDialogService _dialogs;
    private readonly IStatusNotes _notes;
    private readonly IApplicationLifetimeService _lifetime;
    private readonly IUiDispatcher _dispatcher;
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly IExclusiveGate _gate;
    private readonly ILogger<SelfUpdateWorkflow> _logger;
    private readonly ILogger<SelfUpdateDialogViewModel> _promptLogger;

    public SelfUpdateWorkflow(
        ISelfUpdateService service,
        IOperationTracker tracker,
        IDialogService dialogs,
        IStatusNotes notes,
        IApplicationLifetimeService lifetime,
        IUiDispatcher dispatcher,
        IOptionsMonitor<QmmSettings> settings,
        IExclusiveGate gate,
        ILogger<SelfUpdateWorkflow> logger,
        ILogger<SelfUpdateDialogViewModel> promptLogger)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(lifetime);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(gate);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(promptLogger);
        _service = service;
        _tracker = tracker;
        _dialogs = dialogs;
        _notes = notes;
        _lifetime = lifetime;
        _dispatcher = dispatcher;
        _settings = settings;
        _gate = gate;
        _logger = logger;
        _promptLogger = promptLogger;
    }

    /// <inheritdoc />
    public Task<bool> RunAsync(CancellationToken cancellationToken = default) => RunExclusiveAsync(CheckTrigger.Startup, cancellationToken);

    /// <inheritdoc />
    public Task CheckAsync(CancellationToken cancellationToken = default) => RunExclusiveAsync(CheckTrigger.Menu, cancellationToken);

    private async Task<bool> RunExclusiveAsync(CheckTrigger trigger, CancellationToken cancellationToken)
    {
        using var running = _gate.TryEnter();
        if (running is null)
        {
            _logger.LogInformation("A QMM update check is already running; the new one was ignored");
            return false;
        }

        return await CheckAndOfferAsync(trigger, cancellationToken);
    }

    private async Task<bool> CheckAndOfferAsync(CheckTrigger trigger, CancellationToken cancellationToken)
    {
        var channel = _settings.CurrentValue.QmmUpdateChannel;
        SelfUpdateCheckResult result;
        try
        {
            result = await _service.CheckAsync(channel, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "The QMM update check failed");

            await ReportFailureAsync(trigger, exception.Message);
            return false;
        }

        if (result.IsFailed)
        {
            await ReportFailureAsync(trigger, result.Error);
            return false;
        }

        RemoveStartupNote();
        if (result.Offer is not { } offer)
        {
            // The startup check stays quiet; only the menu check says why nothing is offered.
            if (trigger == CheckTrigger.Menu)
            {
                await _dialogs.ShowMessageAsync(Title, result.Status == SelfUpdateCheckStatus.NoReleaseOnChannel
                    ? $"No QMM release has been published yet. You're running {result.CurrentVersion}."
                    : $"You're on the latest version ({result.CurrentVersion}).");
            }

            return false;
        }

        var outcome = await PromptAsync(offer, channel);
        return ApplyOutcome(offer, outcome);
    }

    // Shows the prompt and returns the outcome of its last "Update now", or null when none completed.
    private async Task<SelfUpdateOutcome?> PromptAsync(SelfUpdateOffer offer, QmmUpdateChannel channel)
    {
        // The outcome comes from the last "Update now" itself, not from the prompt's result: a prompt closed through
        // the title bar just as the download completed has no result, although the update is set to be applied at
        // exit (review PA-A5). Closing the prompt cancels a download still running; its end is awaited here.
        Task<SelfUpdateOutcome>? updating = null;
        using (var prompt = new SelfUpdateDialogViewModel(
            offer,
            (progress, token) => updating = UpdateAsync(offer, channel, progress, token),
            _tracker,
            _dispatcher,
            _promptLogger))
        {
            await _dialogs.ShowDialogAsync(prompt);
        }

        if (updating is not { } update)
        {
            return null;
        }

        // The prompt has shown or logged its failure; only a completed update counts here.
        await ((Task)update).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
        return update.IsCompletedSuccessfully ? update.Result : null;
    }

    // A restart shuts QMM down (true); an update put off is logged.
    private bool ApplyOutcome(SelfUpdateOffer offer, SelfUpdateOutcome? outcome)
    {
        switch (outcome)
        {
            case SelfUpdateOutcome.Restarting:
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Shutting down so QMM {NewVersion} can be applied", offer.NewVersion);
                }

                _lifetime.Shutdown();
                return true;
            case null:
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("The QMM {NewVersion} update was put off", offer.NewVersion);
                }

                return false;
            default:
                return false;
        }
    }

    private async Task<SelfUpdateOutcome> UpdateAsync(
        SelfUpdateOffer offer,
        QmmUpdateChannel channel,
        IProgress<int> progress,
        CancellationToken cancellationToken)
    {
        // The prompt disables "Update now" while an operation runs; this catches one that started in between.
        if (_tracker.Running is [var running, ..])
        {
            throw new InvalidOperationException($"\"{running}\" is still running. Try again when it has finished.");
        }

        using (_tracker.Begin(OperationName))
        {
            return await _service.UpdateAsync(offer, channel, progress, cancellationToken);
        }
    }

    // Startup failures are quiet: a status-bar note (the details are logged). Menu failures show a dialog.
    private async Task ReportFailureAsync(CheckTrigger trigger, string error)
    {
        if (trigger == CheckTrigger.Menu)
        {
            await _dialogs.ShowErrorAsync(CheckFailedTitle, error);
            return;
        }

        RemoveStartupNote();
        _startupNote = StartupNotePrefix + error;
        _notes.Add(_startupNote);
    }

    private void RemoveStartupNote()
    {
        if (_startupNote is not null)
        {
            _notes.Remove(_startupNote);
            _startupNote = null;
        }
    }
}