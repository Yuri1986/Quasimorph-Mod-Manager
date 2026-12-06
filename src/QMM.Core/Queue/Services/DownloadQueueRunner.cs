using Microsoft.Extensions.Logging;

using QMM.Core.Installation.Models;
using QMM.Core.Queue.Abstractions;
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
/// baseline. An item that fails doesn't stop the others.
/// </summary>
public sealed class DownloadQueueRunner : IDownloadQueueRunner
{
    private const string UnavailableSentence = $"It {WorkshopItemLookup.UnavailableReason}.";

    private readonly IDownloadQueue _queue;
    private readonly IWorkshopApiClient _api;
    private readonly IWorkshopInstallPlanner _planner;
    private readonly IWorkshopItemsInstaller _itemsInstaller;
    private readonly ILogger<DownloadQueueRunner> _logger;

    public DownloadQueueRunner(
        IDownloadQueue queue,
        IWorkshopApiClient api,
        IWorkshopInstallPlanner planner,
        IWorkshopItemsInstaller itemsInstaller,
        ILogger<DownloadQueueRunner> logger)
    {
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(planner);
        ArgumentNullException.ThrowIfNull(itemsInstaller);
        ArgumentNullException.ThrowIfNull(logger);
        _queue = queue;
        _api = api;
        _planner = planner;
        _itemsInstaller = itemsInstaller;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<QueueRunResult> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        await _queue.LoadAsync(cancellationToken).ConfigureAwait(false);
        var entries = _queue.Entries.Where(entry => entry.WorkshopId is not null).ToList();
        if (entries.Count == 0)
        {
            return QueueRunResult.Empty;
        }

        var installed = new List<string>();
        var failures = new List<InstallFailure>();
        var cancelled = new List<string>();
        var warnings = new List<string>();

        // Step 6 needs time_updated from the same answer as the check, so the details are read again now.
        progress?.Report($"Reading details of {entries.Count} Workshop items");
        var details = await GetDetailsAsync(entries, warnings, cancellationToken).ConfigureAwait(false);
        var toDownload = new List<QueueEntry>();
        var requests = new List<WorkshopInstallRequest>();
        foreach (var entry in entries)
        {
            var id = entry.WorkshopId!.Value;
            if (details is null)
            {
                // Without details the item is still installed, as "<id>" with an unknown baseline.
                toDownload.Add(entry);
                requests.Add(new WorkshopInstallRequest(id, entry.DisplayTitle, null));
                continue;
            }

            var plan = _planner.Plan(id, entry.DisplayTitle, details.GetValueOrDefault(id), UnavailableSentence);
            if (plan.Request is { } request)
            {
                toDownload.Add(entry);
                requests.Add(request);
            }
            else
            {
                await FailAsync(entry, entry.DisplayTitle, plan.Reason ?? UnavailableSentence, failures).ConfigureAwait(false);
            }
        }

        var byId = toDownload.ToDictionary(entry => entry.WorkshopId!.Value);
        await foreach (var outcome in _itemsInstaller.InstallAsync(requests, progress, cancellationToken).ConfigureAwait(false))
        {
            var entry = byId[outcome.Id];
            switch (outcome.Status)
            {
                case InstallOutcomeStatus.Installed:
                    await _queue.RemoveAsync([entry.Key], CancellationToken.None).ConfigureAwait(false);
                    installed.Add(outcome.Title);
                    warnings.AddRange(outcome.Warnings);
                    break;
                case InstallOutcomeStatus.Cancelled:
                    await _queue.MarkQueuedAsync(entry.Key, CancellationToken.None).ConfigureAwait(false);
                    cancelled.Add(outcome.Title);
                    break;
                default:
                    await FailAsync(entry, outcome.Title, outcome.Error ?? WorkshopItemsInstaller.NoDownloadReason, failures).ConfigureAwait(false);
                    break;
            }
        }

        return new QueueRunResult(installed, failures, cancelled, warnings);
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

        _logger.LogWarning("Couldn't read Workshop details before downloading: {Error}", result.Error.Message);
        warnings.Add(
            $"Couldn't read the items' details from Steam ({result.Error.Message}). New mods are installed into folders named by their ID, and their update baseline is unknown.");
        return null;
    }

    private async Task FailAsync(QueueEntry entry, string title, string error, List<InstallFailure> failures)
    {
        _logger.LogWarning("Workshop item {QueueItem} failed: {Error}", entry.Key, error);
        failures.Add(new InstallFailure(title, error));
        await _queue.MarkFailedAsync(entry.Key, error, CancellationToken.None).ConfigureAwait(false);
    }
}