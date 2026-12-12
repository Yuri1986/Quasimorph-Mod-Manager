using Microsoft.Extensions.Logging;

using QMM.Core.Installation.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Exceptions;
using QMM.Core.Queue.Models;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Models;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.Queue.Services;

/// <summary>
/// <see cref="IDownloadQueueRunner" />: details from Steam (title, app check and the <c>time_updated</c> recorded as
/// the baseline), then <see cref="IWorkshopItemsInstaller" /> (one batched SteamCMD download and the install path for
/// each item in queue order). When
/// the details call fails, the items are still downloaded and installed as <c>"&lt;id&gt;"</c> with an unknown
/// baseline. An item that fails doesn't stop the others. An item installed and pinned (<see cref="WorkshopModSource.Pinned" />
/// in <c>state.json</c>) isn't downloaded: it leaves the queue with a warning, and its copy stays as it is. The items handed to SteamCMD show as downloading
/// (<see cref="IQueueActivity" />) until each one's outcome is recorded. A cancel by the caller's token throws
/// <see cref="QueueRunCancelledException" /> with what the run did before it.
/// </summary>
public sealed class DownloadQueueRunner : IDownloadQueueRunner
{
    private readonly IDownloadQueue _queue;
    private readonly IWorkshopApiClient _api;
    private readonly IWorkshopInstallPlanner _planner;
    private readonly IWorkshopItemsInstaller _itemsInstaller;
    private readonly IModStateStore _stateStore;
    private readonly IQueueActivity _activity;
    private readonly ILogger<DownloadQueueRunner> _logger;

    public DownloadQueueRunner(
        IDownloadQueue queue,
        IWorkshopApiClient api,
        IWorkshopInstallPlanner planner,
        IWorkshopItemsInstaller itemsInstaller,
        IModStateStore stateStore,
        IQueueActivity activity,
        ILogger<DownloadQueueRunner> logger)
    {
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(planner);
        ArgumentNullException.ThrowIfNull(itemsInstaller);
        ArgumentNullException.ThrowIfNull(stateStore);
        ArgumentNullException.ThrowIfNull(activity);
        ArgumentNullException.ThrowIfNull(logger);
        _queue = queue;
        _api = api;
        _planner = planner;
        _itemsInstaller = itemsInstaller;
        _stateStore = stateStore;
        _activity = activity;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<QueueRunResult> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var run = new RunState();
        try
        {
            await _queue.LoadAsync(cancellationToken).ConfigureAwait(false);
            var entries = _queue.Entries.Where(entry => entry.WorkshopId is not null).ToList();
            if (entries.Count == 0)
            {
                return QueueRunResult.Empty;
            }

            await RunEntriesAsync(entries, run, progress, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException exception) when (cancellationToken.IsCancellationRequested)
        {
            // What was installed before the cancel (and its warnings) travels with the cancel; the rest stays queued.
            // The caller logs the stop of the whole run; this only records where it landed.
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("The Workshop entries of the download queue were cancelled after installing {Count} item(s)", run.Installed.Count);
            }

            throw new QueueRunCancelledException(run.ToResult(), exception);
        }

        return run.ToResult();
    }

    private async Task RunEntriesAsync(
        List<QueueEntry> entries,
        RunState run,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        entries = await SkipPinnedAsync(entries, run.Warnings, cancellationToken).ConfigureAwait(false);
        if (entries.Count == 0)
        {
            return;
        }

        // Step 6 needs time_updated from the same answer as the check, so the details are read again now.
        progress?.Report($"Reading details of {entries.Count} Workshop items");
        var details = await GetDetailsAsync(entries, run.Warnings, cancellationToken).ConfigureAwait(false);
        var requests = await PlanAsync(entries, details, run).ConfigureAwait(false);
        _activity.Set(run.Downloading.Values.Select(entry => entry.Key), QueueEntryActivity.Downloading);
        try
        {
            await foreach (var outcome in _itemsInstaller.InstallAsync(requests, progress, cancellationToken).ConfigureAwait(false))
            {
                await RecordAsync(run.Downloading[outcome.Id], outcome, run).ConfigureAwait(false);
                run.Downloading.Remove(outcome.Id);
            }
        }
        finally
        {
            // A cancel or an unexpected error ends the run before every outcome is in: the entries left stop showing
            // as downloading.
            foreach (var entry in run.Downloading.Values)
            {
                _activity.Clear(entry.Key);
            }
        }
    }

    // A pinned mod keeps its copy: its entry leaves the queue with a warning, and the others go on.
    private async Task<List<QueueEntry>> SkipPinnedAsync(List<QueueEntry> entries, List<string> warnings, CancellationToken cancellationToken)
    {
        var state = await _stateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        var pinned = state.Values
            .Select(entry => entry.Source)
            .OfType<WorkshopModSource>()
            .Where(source => source.Pinned)
            .Select(source => source.WorkshopId)
            .ToHashSet();
        var skipped = entries.Where(entry => pinned.Contains(entry.WorkshopId!.Value)).ToList();
        foreach (var entry in skipped)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Skipped Workshop item {QueueItem}: the installed copy is pinned", entry.Key);
            }

            warnings.Add($"{entry.DisplayTitle} is pinned, so its installed copy was kept. Unpin it in the details panel to update it.");
            await _queue.RemoveAsync([entry.Key], CancellationToken.None).ConfigureAwait(false);
        }

        return [.. entries.Except(skipped)];
    }

    // The install request of each entry that can be downloaded (remembered in run.Downloading); the others fail.
    private async Task<List<WorkshopInstallRequest>> PlanAsync(
        List<QueueEntry> entries,
        Dictionary<ulong, WorkshopItemLookup>? details,
        RunState run)
    {
        var requests = new List<WorkshopInstallRequest>();
        foreach (var entry in entries)
        {
            var id = entry.WorkshopId!.Value;
            if (details is null)
            {
                // Without details the item is still installed, as "<id>" with an unknown baseline.
                run.Downloading.Add(id, entry);
                requests.Add(new WorkshopInstallRequest(id, entry.DisplayTitle, null));
                continue;
            }

            var plan = _planner.Plan(id, entry.DisplayTitle, details.GetValueOrDefault(id), WorkshopInstallPlanner.UnavailableSentence);
            switch (plan)
            {
                case WorkshopInstallAccepted accepted:
                    run.Downloading.Add(id, entry);
                    requests.Add(accepted.Request);
                    break;
                case WorkshopInstallRejected rejected:
                    _logger.LogWarning("Workshop item {QueueItem} failed: {Error}", entry.Key, rejected.Reason);
                    await FailAsync(entry, entry.DisplayTitle, rejected.Reason, run.Failures).ConfigureAwait(false);
                    break;
            }
        }

        return requests;
    }

    // An installed item leaves the queue, a cancelled one stays queued, a failed one is marked failed.
    private async Task RecordAsync(QueueEntry entry, WorkshopInstallOutcome outcome, RunState run)
    {
        switch (outcome.Status)
        {
            case InstallOutcomeStatus.Installed:
                await _queue.RemoveAsync([entry.Key], CancellationToken.None).ConfigureAwait(false);
                run.Installed.Add(outcome.Title);
                run.Warnings.AddRange(outcome.Warnings);
                break;
            case InstallOutcomeStatus.Cancelled:
                await _queue.MarkQueuedAsync(entry.Key, CancellationToken.None).ConfigureAwait(false);
                run.Cancelled.Add(outcome.Title);
                break;
            default:
                var error = outcome.Error ?? WorkshopInstallOutcome.NoDownloadReason;
                // The Workshop items installer logged the failure where it happened.
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("Workshop item {QueueItem} failed: {Error}", entry.Key, error);
                }

                await FailAsync(entry, outcome.Title, error, run.Failures).ConfigureAwait(false);
                break;
        }

        _activity.Clear(entry.Key);
    }

    private async Task<Dictionary<ulong, WorkshopItemLookup>?> GetDetailsAsync(
        List<QueueEntry> entries,
        List<string> warnings,
        CancellationToken cancellationToken)
    {
        var result = await _api.GetDetailsAsync(entries.Select(entry => entry.WorkshopId!.Value), cancellationToken).ConfigureAwait(false);
        if (result.IsSuccess)
        {
            return result.Value.ToDictionary(lookup => lookup.Id);
        }

        _logger.LogWarning("Couldn't read Workshop details before downloading ({Kind}): {Error}", result.Error.Kind, result.Error.Message);
        warnings.Add(
            $"Couldn't read the items' details from Steam ({result.Error.Message}). New mods are installed into folders named by their ID, and their update baseline is unknown.");
        return null;
    }

    // The caller has logged the failure.
    private async Task FailAsync(QueueEntry entry, string title, string error, List<InstallFailure> failures)
    {
        failures.Add(new InstallFailure(title, error));
        await _queue.MarkFailedAsync(entry.Key, error, CancellationToken.None).ConfigureAwait(false);
        _activity.Clear(entry.Key);
    }

    /// <summary>
    /// What one run has done so far, and the entries being downloaded by Workshop ID (until their outcome is in).
    /// </summary>
    private sealed class RunState
    {
        public Dictionary<ulong, QueueEntry> Downloading { get; } = [];

        public List<string> Installed { get; } = [];

        public List<InstallFailure> Failures { get; } = [];

        public List<string> Cancelled { get; } = [];

        public List<string> Warnings { get; } = [];

        public QueueRunResult ToResult() => new(Installed, Failures, Cancelled, Warnings);
    }
}