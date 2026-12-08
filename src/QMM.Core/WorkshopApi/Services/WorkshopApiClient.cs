using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.WorkshopApi.Services;

/// <summary>
/// Batches Workshop requests, maps Steam's answers to QMM's models and rejects items for other apps.
/// </summary>
public sealed class WorkshopApiClient : IWorkshopApiClient
{
    private const int SteamOk = 1;

    // The Unix times DateTimeOffset can represent (0001-01-01 to 9999-12-31).
    private const long MinUnixSeconds = -62_135_596_800;
    private const long MaxUnixSeconds = 253_402_300_799;

    private readonly IWorkshopApiTransport _transport;
    private readonly WorkshopApiOptions _options;
    private readonly ILogger<WorkshopApiClient> _logger;

    private readonly Endpoint<PublishedFileDetailsResponse, PublishedFileDetailsEntry> _details = new(
        SteamWebApiPaths.PublishedFileDetails,
        "itemcount",
        response => response.Result,
        response => response.PublishedFileDetails,
        entry => entry.PublishedFileId);

    private readonly Endpoint<CollectionDetailsResponse, CollectionDetailsEntry> _collections = new(
        SteamWebApiPaths.CollectionDetails,
        "collectioncount",
        response => response.Result,
        response => response.CollectionDetails,
        entry => entry.PublishedFileId);

    public WorkshopApiClient(IWorkshopApiTransport transport, WorkshopApiOptions options, ILogger<WorkshopApiClient> logger)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _transport = transport;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>> GetDetailsAsync(
        IEnumerable<ulong> ids,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);

        return await LookUpInBatchesAsync(ids, _details, ToLookup, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<WorkshopApiResult<IReadOnlyList<WorkshopCollectionLookup>>> GetCollectionsAsync(
        IEnumerable<ulong> ids,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);

        return await LookUpInBatchesAsync(ids, _collections, ToCollection, cancellationToken).ConfigureAwait(false);
    }

    // Posts the distinct IDs in batches of MaxBatchSize (at least 1) and maps each ID to its entry in Steam's answer (or to null).
    // The first failed or rejected batch fails the whole lookup.
    private async Task<WorkshopApiResult<IReadOnlyList<TLookup>>> LookUpInBatchesAsync<TResponse, TEntry, TLookup>(
        IEnumerable<ulong> ids,
        Endpoint<TResponse, TEntry> endpoint,
        Func<ulong, TEntry?, TLookup> map,
        CancellationToken cancellationToken)
        where TResponse : class
        where TEntry : class
    {
        var lookups = new List<TLookup>();
        foreach (var batch in ids.Distinct().Chunk(Math.Max(1, _options.MaxBatchSize)))
        {
            var result = await _transport.PostAsync<SteamResponseEnvelope<TResponse>>(
                    endpoint.Path,
                    BuildForm(endpoint.CountField, batch),
                    cancellationToken)
                .ConfigureAwait(false);
            if (!result.IsSuccess)
            {
                return new(result.Error);
            }

            if (result.Value.Response is not { } response || endpoint.ResultOf(response) != SteamOk)
            {
                return new(RequestRejected(result.Value.Response is { } rejected ? endpoint.ResultOf(rejected) : null));
            }

            var entries = IndexById(endpoint.EntriesOf(response), endpoint.IdOf);
            lookups.AddRange(batch.Select(id => map(id, entries.GetValueOrDefault(id))));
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
            return new(id, WorkshopCollectionStatus.Unavailable, [], []);
        }

        var children = entry.Children ?? [];
        if (children.Count == 0)
        {
            return new(id, WorkshopCollectionStatus.NotACollection, [], []);
        }

        var items = children
            .Where(c => c.FileType != CollectionChildEntry.CollectionFileType)
            .Select(c => c.PublishedFileId)
            .ToList();
        var collections = children
            .Where(c => c.FileType == CollectionChildEntry.CollectionFileType)
            .Select(c => c.PublishedFileId)
            .ToList();
        return new(id, WorkshopCollectionStatus.Ok, items, collections);
    }

    private WorkshopItemLookup ToLookup(ulong id, PublishedFileDetailsEntry? entry)
    {
        if (entry is null || entry.Result != SteamOk)
        {
            return new(id, WorkshopItemStatus.Unavailable, null, entry?.ConsumerAppId);
        }

        if (entry.ConsumerAppId != _options.AppId)
        {
            _logger.LogWarning(
                "Workshop item {WorkshopId} belongs to app {ConsumerAppId}, not {AppId}; rejected",
                id,
                entry.ConsumerAppId,
                _options.AppId);
            return new(id, WorkshopItemStatus.WrongApp, null, entry.ConsumerAppId);
        }

        var details = new WorkshopItemDetails(
            id,
            entry.Title ?? string.Empty,
            DateTimeOffset.FromUnixTimeSeconds(UpdateTimeOf(id, entry.TimeUpdated)),
            entry.Creator == 0 ? null : entry.Creator);
        if (entry.Banned)
        {
            _logger.LogWarning("Workshop item {WorkshopId} is banned on Steam: {BanReason}", id, entry.BanReason);
            var reason = string.IsNullOrWhiteSpace(entry.BanReason) ? null : entry.BanReason.Trim();
            return new(id, WorkshopItemStatus.Banned, details, entry.ConsumerAppId, reason);
        }

        return new(id, WorkshopItemStatus.Ok, details, entry.ConsumerAppId);
    }

    // A time outside what DateTimeOffset can hold is clamped to its range, so one garbage entry never fails the lookup.
    private long UpdateTimeOf(ulong id, long timeUpdated)
    {
        var clamped = Math.Clamp(timeUpdated, MinUnixSeconds, MaxUnixSeconds);
        if (clamped != timeUpdated)
        {
            _logger.LogWarning(
                "Workshop item {WorkshopId} has an update time out of range ({TimeUpdated}); clamped",
                id,
                timeUpdated);
        }

        return clamped;
    }

    /// <summary>
    /// One batched Steam Web API method: where to post, how the form counts the IDs, and how to read the answer.
    /// </summary>
    /// <param name="Path">The method's path, relative to <see cref="WorkshopApiOptions.BaseAddress" />.</param>
    /// <param name="CountField">The form field that holds the number of IDs.</param>
    /// <param name="ResultOf">The answer's result code (1 is OK).</param>
    /// <param name="EntriesOf">The answer's entries.</param>
    /// <param name="IdOf">An entry's Workshop ID.</param>
    private sealed record Endpoint<TResponse, TEntry>(
        string Path,
        string CountField,
        Func<TResponse, int> ResultOf,
        Func<TResponse, IReadOnlyList<TEntry>?> EntriesOf,
        Func<TEntry, ulong> IdOf);
}