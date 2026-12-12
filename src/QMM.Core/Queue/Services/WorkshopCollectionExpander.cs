using Microsoft.Extensions.Logging;

using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.Queue.Services;

/// <summary>
/// <see cref="IWorkshopCollectionExpander" /> on <see cref="IWorkshopApiClient" />.
/// </summary>
public sealed class WorkshopCollectionExpander : IWorkshopCollectionExpander
{
    private readonly IWorkshopApiClient _api;
    private readonly ILogger<WorkshopCollectionExpander> _logger;

    public WorkshopCollectionExpander(
        IWorkshopApiClient api,
        ILogger<WorkshopCollectionExpander> logger)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(logger);
        _api = api;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<WorkshopCollectionExpansion> ExpandAsync(IReadOnlyList<ulong> ids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var distinct = ids.Distinct().ToList();
        if (distinct.Count == 0)
        {
            return new WorkshopCollectionExpansion([], [], null);
        }

        var result = await _api.GetCollectionsAsync(distinct, cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            _logger.LogWarning("Couldn't check whether {WorkshopIds} are collections ({Kind}): {Error}", distinct, result.Error.Kind, result.Error.Message);
            return new WorkshopCollectionExpansion(
                distinct,
                [],
                $"Couldn't check with Steam whether the items are collections ({result.Error.Message}). A collection added now is queued as one item and its download fails.");
        }

        var items = new List<ulong>();
        var collections = new List<WorkshopCollection>();
        foreach (var lookup in result.Value)
        {
            if (lookup.Status == WorkshopCollectionStatus.Ok)
            {
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug(
                        "Workshop item {WorkshopId} is a collection of {ItemCount} items and {CollectionCount} collections",
                        lookup.Id,
                        lookup.ItemIds.Count,
                        lookup.CollectionIds.Count);
                }

                collections.Add(new WorkshopCollection(lookup.Id, lookup.ItemIds, lookup.CollectionIds));
            }
            else
            {
                items.Add(lookup.Id);
            }
        }

        return new WorkshopCollectionExpansion(items, collections, null);
    }
}