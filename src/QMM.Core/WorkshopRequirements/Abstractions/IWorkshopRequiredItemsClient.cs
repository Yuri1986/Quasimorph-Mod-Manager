using QMM.Core.WorkshopRequirements.Models;

namespace QMM.Core.WorkshopRequirements.Abstractions;

/// <summary>
/// Reads one item's required items from its Workshop detail page over HTTP (the Web API returns none without a key).
/// </summary>
public interface IWorkshopRequiredItemsClient
{
    /// <summary>
    /// Fetches and parses the detail page of <paramref name="id" />. Failures are results, not exceptions.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<WorkshopRequiredItemsLookup> GetAsync(ulong id, CancellationToken cancellationToken = default);
}