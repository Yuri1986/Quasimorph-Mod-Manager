namespace QMM.Core.Queue.Models;

/// <summary>
/// A Workshop collection found among the IDs the user asked to queue.
/// </summary>
/// <param name="Id">The collection's Workshop ID.</param>
/// <param name="ItemIds">Its child items, in Steam's order.</param>
/// <param name="NestedCollectionIds">Collections inside it, which aren't expanded (spec "Steam Web API").</param>
public sealed record WorkshopCollection(ulong Id, IReadOnlyList<ulong> ItemIds, IReadOnlyList<ulong> NestedCollectionIds);