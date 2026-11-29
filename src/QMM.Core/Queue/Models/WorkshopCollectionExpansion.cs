namespace QMM.Core.Queue.Models;

/// <summary>
/// Workshop IDs split into single items and collections.
/// </summary>
/// <param name="ItemIds">The IDs that aren't collections (or that Steam doesn't know), in the order asked.</param>
/// <param name="Collections">The collections, in the order asked.</param>
/// <param name="Warning">Set when Steam couldn't be asked: every ID is then treated as an item.</param>
public sealed record WorkshopCollectionExpansion(
    IReadOnlyList<ulong> ItemIds,
    IReadOnlyList<WorkshopCollection> Collections,
    string? Warning);