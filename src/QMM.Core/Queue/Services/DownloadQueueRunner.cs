using Microsoft.Extensions.Logging;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Exceptions;
using QMM.Core.Installation.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.Queue.Services;

/// <summary>
/// <see cref="IDownloadQueueRunner" />: details from Steam (title, app check and the <c>time_updated</c> recorded as
/// the baseline), one batched SteamCMD download, then <see cref="IModInstaller" /> for each item in queue order. When
/// the details call fails, the items are still downloaded and installed as <c>"&lt;id&gt;"</c> with an unknown
/// baseline. An item that fails doesn't stop the others.
/// </summary>
public sealed class DownloadQueueRunner(
    IDownloadQueue queue,
    IWorkshopApiClient api,
    ISteamCmdClient steamCmd,
    IWorkshopModSourceFactory sources,
    IModInstaller installer,
    ILogger<DownloadQueueRunner> logger) : IDownloadQueueRunner
{
    /// <summary>
    /// The error recorded when SteamCMD gave no reason.
    /// </summary>
    public const string NoDownloadReason = "SteamCMD didn't download it.";

    /// <inheritdoc />
    public async Task<QueueRunResult> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        await queue.LoadAsync(cancellationToken);
        var entries = queue.Entries.Where(entry => entry.WorkshopId is not null).ToList();
        if (entries.Count == 0)
        {
            return QueueRunResult.Empty;
        }

        var installed = new List<string>();
        var failures = new List<QueueItemFailure>();
        var cancelled = new List<string>();
        var warnings = new List<string>();

        // Step 6 needs time_updated from the same answer as the check, so the details are read again now.
        progress?.Report($"Reading details of {entries.Count} Workshop items");
        var details = await GetDetailsAsync(entries, warnings, cancellationToken);
        var toDownload = new List<QueueEntry>();
        foreach (var entry in entries)
        {
            var lookup = details?.GetValueOrDefault(entry.WorkshopId!.Value);
            if (details is not null && lookup?.Status != WorkshopItemStatus.Ok)
            {
                var reason = lookup?.Status == WorkshopItemStatus.WrongApp
                    ? $"It {WorkshopQueueCandidateResolver.WrongAppReason}."
                    : $"It {WorkshopQueueCandidateResolver.UnavailableReason}.";
                await FailAsync(entry, entry.DisplayTitle, reason, failures);
            }
            else
            {
                toDownload.Add(entry);
            }
        }

        if (toDownload.Count == 0)
        {
            return new QueueRunResult(installed, failures, cancelled, warnings);
        }

        progress?.Report($"Downloading {toDownload.Count} Workshop items with SteamCMD");
        var download = await steamCmd.DownloadAsync(toDownload.Select(entry => entry.WorkshopId!.Value), cancellationToken);
        var results = download.Items.ToDictionary(item => item.Id);
        foreach (var entry in toDownload)
        {
            var id = entry.WorkshopId!.Value;
            var itemDetails = details?.GetValueOrDefault(id)?.Details;
            var title = itemDetails?.Title is { Length: > 0 } fresh ? fresh : entry.DisplayTitle;
            var item = results.GetValueOrDefault(id);
            if (item?.Path is not { } path)
            {
                await FailAsync(entry, title, item?.Error ?? download.Problem?.FullText ?? NoDownloadReason, failures);
                continue;
            }

            progress?.Report($"Installing {title}");
            var source = sources.Create(id, path, itemDetails);
            try
            {
                var result = await installer.InstallAsync(source, cancellationToken);
                if (result.Status == ModInstallStatus.Installed)
                {
                    await queue.RemoveAsync([entry.Key], CancellationToken.None);
                    installed.Add(title);
                    warnings.AddRange(result.Warnings);
                }
                else
                {
                    await CleanUpAsync(source);
                    await queue.MarkQueuedAsync(entry.Key, CancellationToken.None);
                    cancelled.Add(title);
                }
            }
            catch (ModInstallException exception)
            {
                logger.LogError(exception, "Couldn't install Workshop item {WorkshopId}", id);
                await CleanUpAsync(source);
                await FailAsync(entry, title, exception.Message, failures);
            }
        }

        return new QueueRunResult(installed, failures, cancelled, warnings);
    }

    private async Task<Dictionary<ulong, WorkshopItemLookup>?> GetDetailsAsync(
        List<QueueEntry> entries,
        List<string> warnings,
        CancellationToken cancellationToken)
    {
        var result = await api.GetDetailsAsync(entries.Select(entry => entry.WorkshopId!.Value), cancellationToken);
        if (result.IsSuccess)
        {
            return result.Value.ToDictionary(lookup => lookup.Id);
        }

        logger.LogWarning("Couldn't read Workshop details before downloading: {Error}", result.Error.Message);
        warnings.Add(
            $"Couldn't read the items' details from Steam ({result.Error.Message}). New mods are installed into folders named by their ID, and their update baseline is unknown.");
        return null;
    }

    private async Task FailAsync(QueueEntry entry, string title, string error, List<QueueItemFailure> failures)
    {
        logger.LogWarning("Workshop item {QueueItem} failed: {Error}", entry.Key, error);
        failures.Add(new QueueItemFailure(title, error));
        await queue.MarkFailedAsync(entry.Key, error, CancellationToken.None);
    }

    private async Task CleanUpAsync(IModSource source)
    {
        try
        {
            await source.CleanUpAsync(CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Couldn't delete the downloaded copy in {SourceFolder}", source.SourceFolder);
        }
    }
}