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
    /// Gets the children of a Workshop collection.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<WorkshopApiResult<WorkshopCollectionLookup>> GetCollectionChildrenAsync(
        ulong id,
        CancellationToken cancellationToken = default);
}