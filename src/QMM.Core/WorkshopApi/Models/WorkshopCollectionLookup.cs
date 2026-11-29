namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// The answer for one requested collection.
/// </summary>
/// <param name="Id">The requested Workshop ID.</param>
/// <param name="Status">Whether the ID is a collection.</param>
/// <param name="SteamResult">Steam's per-item <c>result</c> code (1 = OK, 0 = missing from the answer).</param>
/// <param name="ItemIds">The child items, in Steam's order.</param>
/// <param name="CollectionIds">Child collections (nested), in Steam's order; not expanded.</param>
public sealed record WorkshopCollectionLookup(
    ulong Id,
    WorkshopCollectionStatus Status,
    int SteamResult,
    IReadOnlyList<ulong> ItemIds,
    IReadOnlyList<ulong> CollectionIds);