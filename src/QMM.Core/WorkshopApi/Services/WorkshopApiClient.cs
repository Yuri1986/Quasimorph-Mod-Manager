using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.WorkshopApi.Services;

/// <summary>
/// Batches Workshop requests, maps Steam's answers to QMM's models and rejects items for other apps.
/// </summary>
public sealed class WorkshopApiClient(
    IWorkshopApiTransport transport,
    WorkshopApiOptions options,
    ILogger<WorkshopApiClient> logger) : IWorkshopApiClient
{
    private const int SteamOk = 1;

    /// <inheritdoc />
    public async Task<WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>> GetDetailsAsync(
        IEnumerable<ulong> ids,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);

        var lookups = new List<WorkshopItemLookup>();
        foreach (var batch in ids.Distinct().Chunk(options.MaxBatchSize))
        {
            var result = await transport.PostAsync<SteamResponseEnvelope<PublishedFileDetailsResponse>>(
                    SteamWebApiPaths.PublishedFileDetails,
                    BuildForm("itemcount", batch),
                    cancellationToken)
                .ConfigureAwait(false);
            if (!result.IsSuccess)
            {
                return new(result.Error);
            }

            if (result.Value.Response is not { Result: SteamOk } response)
            {
                return new(RequestRejected(result.Value.Response?.Result));
            }

            var entries = IndexById(response.PublishedFileDetails, entry => entry.PublishedFileId);
            lookups.AddRange(batch.Select(id => ToLookup(id, entries.GetValueOrDefault(id))));
        }

        return new(lookups);
    }

    /// <inheritdoc />
    public async Task<WorkshopApiResult<WorkshopCollectionLookup>> GetCollectionChildrenAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var result = await GetCollectionsAsync([id], cancellationToken).ConfigureAwait(false);
        return result.IsSuccess ? new(result.Value.Single()) : new(result.Error);
    }

    /// <inheritdoc />
    public async Task<WorkshopApiResult<IReadOnlyList<WorkshopCollectionLookup>>> GetCollectionsAsync(
        IEnumerable<ulong> ids,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);

        var lookups = new List<WorkshopCollectionLookup>();
        foreach (var batch in ids.Distinct().Chunk(options.MaxBatchSize))
        {
            var result = await transport.PostAsync<SteamResponseEnvelope<CollectionDetailsResponse>>(
                    SteamWebApiPaths.CollectionDetails,
                    BuildForm("collectioncount", batch),
                    cancellationToken)
                .ConfigureAwait(false);
            if (!result.IsSuccess)
            {
                return new(result.Error);
            }

            if (result.Value.Response is not { Result: SteamOk } response)
            {
                return new(RequestRejected(result.Value.Response?.Result));
            }

            var entries = IndexById(response.CollectionDetails, entry => entry.PublishedFileId);
            lookups.AddRange(batch.Select(id => ToCollection(id, entries.GetValueOrDefault(id))));
        }

        return new(lookups);
    }

    private static List<KeyValuePair<string, string>> BuildForm(string countField, ulong[] ids)
    {
        var form = new List<KeyValuePair<string, string>>(ids.Length + 1)
        {
            new(countField, ids.Length.ToString(CultureInfo.InvariantCulture)),
        };
        for (var i = 0; i < ids.Length; i++)
        {
            form.Add(new(
                string.Create(CultureInfo.InvariantCulture, $"publishedfileids[{i}]"),
                ids[i].ToString(CultureInfo.InvariantCulture)));
        }

        return form;
    }

    private static Dictionary<ulong, T> IndexById<T>(IReadOnlyList<T>? entries, Func<T, ulong> id)
    {
        var index = new Dictionary<ulong, T>();
        foreach (var entry in entries ?? [])
        {
            index.TryAdd(id(entry), entry);
        }

        return index;
    }

    private static WorkshopApiError RequestRejected(int? result) =>
        new(
            WorkshopApiErrorKind.InvalidResponse,
            result is null
                ? "Steam's answer had no response."
                : string.Create(CultureInfo.InvariantCulture, $"Steam rejected the request (result {result})."));

    private static WorkshopCollectionLookup ToCollection(ulong id, CollectionDetailsEntry? entry)
    {
        if (entry is null || entry.Result != SteamOk)
        {
            return new(id, WorkshopCollectionStatus.Unavailable, entry?.Result ?? 0, [], []);
        }

        var children = entry.Children ?? [];
        if (children.Count == 0)
        {
            return new(id, WorkshopCollectionStatus.NotACollection, entry.Result, [], []);
        }

        var items = children
            .Where(c => c.FileType != CollectionChildEntry.CollectionFileType)
            .Select(c => c.PublishedFileId)
            .ToList();
        var collections = children
            .Where(c => c.FileType == CollectionChildEntry.CollectionFileType)
            .Select(c => c.PublishedFileId)
            .ToList();
        return new(id, WorkshopCollectionStatus.Ok, entry.Result, items, collections);
    }

    private WorkshopItemLookup ToLookup(ulong id, PublishedFileDetailsEntry? entry)
    {
        if (entry is null || entry.Result != SteamOk)
        {
            return new(id, WorkshopItemStatus.Unavailable, entry?.Result ?? 0, null, entry?.ConsumerAppId);
        }

        if (entry.ConsumerAppId != options.AppId)
        {
            logger.LogWarning(
                "Workshop item {WorkshopId} belongs to app {ConsumerAppId}, not {AppId}; rejected",
                id,
                entry.ConsumerAppId,
                options.AppId);
            return new(id, WorkshopItemStatus.WrongApp, entry.Result, null, entry.ConsumerAppId);
        }

        var details = new WorkshopItemDetails(
            id,
            entry.Title ?? string.Empty,
            DateTimeOffset.FromUnixTimeSeconds(entry.TimeUpdated),
            entry.FileSize,
            options.AppId,
            Uri.TryCreate(entry.PreviewUrl, UriKind.Absolute, out var preview) ? preview : null);
        if (entry.Banned)
        {
            logger.LogWarning("Workshop item {WorkshopId} is banned on Steam: {BanReason}", id, entry.BanReason);
            var reason = string.IsNullOrWhiteSpace(entry.BanReason) ? null : entry.BanReason.Trim();
            return new(id, WorkshopItemStatus.Banned, entry.Result, details, entry.ConsumerAppId, reason);
        }

        return new(id, WorkshopItemStatus.Ok, entry.Result, details, entry.ConsumerAppId);
    }
}