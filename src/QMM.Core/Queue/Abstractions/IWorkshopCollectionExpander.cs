using QMM.Core.Queue.Models;

namespace QMM.Core.Queue.Abstractions;

/// <summary>
/// Finds the collections among Workshop IDs before they are queued (spec "Adding mods", Collections), so the queue only
/// ever holds items.
/// </summary>
public interface IWorkshopCollectionExpander
{
    /// <summary>
    /// Asks Steam, in batched <c>GetCollectionDetails</c> calls, which of <paramref name="ids" /> (duplicates once) are
    /// collections, and returns their children. IDs that aren't collections, or that Steam doesn't know, stay items, so
    /// the details check can give its reason. When Steam can't be asked, every ID is an item, with a warning.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<WorkshopCollectionExpansion> ExpandAsync(IReadOnlyList<ulong> ids, CancellationToken cancellationToken = default);
}