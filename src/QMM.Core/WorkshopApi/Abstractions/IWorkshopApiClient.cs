using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.WorkshopApi.Abstractions;

/// <summary>
/// Reads Steam Workshop item and collection details through the keyless Steam Web API.
/// Network, timeout, HTTP and response problems come back as a <see cref="WorkshopApiError" />, never as exceptions.
/// </summary>
public interface IWorkshopApiClient
{
    /// <summary>
    /// Gets the details of the given items, at most <see cref="WorkshopApiOptions.MaxBatchSize" /> per call.
    /// Duplicate IDs are dropped; the lookups come back in request order.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>> GetDetailsAsync(
        IEnumerable<ulong> ids,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the children of a Workshop collection. Same as <see cref="GetCollectionsAsync" /> with one ID.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<WorkshopApiResult<WorkshopCollectionLookup>> GetCollectionChildrenAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks Steam which of the given IDs are collections and gets their children, at most
    /// <see cref="WorkshopApiOptions.MaxBatchSize" /> per call. Duplicate IDs are dropped; the lookups come back in
    /// request order. An ID that isn't a collection comes back as <see cref="WorkshopCollectionStatus.NotACollection" />
    /// or <see cref="WorkshopCollectionStatus.Unavailable" />.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<WorkshopApiResult<IReadOnlyList<WorkshopCollectionLookup>>> GetCollectionsAsync(
        IEnumerable<ulong> ids,
        CancellationToken cancellationToken = default);
}