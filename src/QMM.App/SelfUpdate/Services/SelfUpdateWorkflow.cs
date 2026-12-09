using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Lifetime.Abstractions;
using QMM.App.SelfUpdate.Abstractions;
using QMM.App.SelfUpdate.ViewModels;
using QMM.App.Settings.Models;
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
/// meanwhile; a restart shuts QMM down normally and Velopack applies the update. The update channel is the setting,
/// widened to the running copy's own kind (<see cref="IUpdateChannelPolicy" />): a release candidate is offered the next
/// candidate and a developer build the next developer build without changing the setting, and both are offered the
/// stable release once that is newer. Register it as a singleton: it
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
    private readonly IVersionProvider _version;
    private readonly IUpdateChannelPolicy _channels;
    private readonly IExclusiveGate _gate;
    private readonly ILogger<SelfUpdateWorkflow> _logger;

    public SelfUpdateWorkflow(
        ISelfUpdateService service,
        IOperationTracker tracker,
        IDialogService dialogs,
        IStatusNotes notes,
        IApplicationLifetimeService lifetime,
        IUiDispatcher dispatcher,
        IOptionsMonitor<QmmSettings> settings,
        IVersionProvider version,
        IUpdateChannelPolicy channels,
        IExclusiveGate gate,
        ILogger<SelfUpdateWorkflow> logger)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(lifetime);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(channels);
        ArgumentNullException.ThrowIfNull(gate);
        ArgumentNullException.ThrowIfNull(logger);
        _service = service;
        _tracker = tracker;
        _dialogs = dialogs;
        _notes = notes;
        _lifetime = lifetime;
        _dispatcher = dispatcher;
        _settings = settings;
        _version = version;
        _channels = channels;
        _gate = gate;
        _logger = logger;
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
        var channel = _channels.Resolve(_settings.CurrentValue.QmmUpdateChannel, _version.InformationalVersion);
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
                    ? NoReleaseMessage(channel, result.CurrentVersion)
                    : $"You're on the latest version ({result.CurrentVersion}).");
            }

            return false;
        }

        SelfUpdateOutcome? outcome;
        using (var prompt = new SelfUpdateDialogViewModel(
            offer,
            (progress, token) => UpdateAsync(offer, channel, progress, token),
            _tracker,
            _dispatcher,
            _logger))
        {
            outcome = await _dialogs.ShowDialogAsync(prompt);
        }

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

    // Names the channel the check used, which may be wider than the setting (the running copy's own kind).
    private static string NoReleaseMessage(QmmUpdateChannel channel, string currentVersion)
    {
        var label = channel switch
        {
            QmmUpdateChannel.Stable => QmmUpdateChannelLabels.Stable,
            QmmUpdateChannel.ReleaseCandidate => QmmUpdateChannelLabels.ReleaseCandidate,
            _ => QmmUpdateChannelLabels.Developer,
        };
        return $"No QMM release has been published on the update channel \"{label}\" yet. You're running {currentVersion}.";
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