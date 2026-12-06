namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// What Steam said about a requested collection.
/// </summary>
public enum WorkshopCollectionStatus
{
    /// <summary>
    /// The ID is a collection with at least one child.
    /// </summary>
    Ok,

    /// <summary>
    /// Steam knows the ID but it has no children: a single item (or an empty collection).
    /// </summary>
    NotACollection,

    /// <summary>
    /// Steam returned no details (its per-item <c>result</c> isn't 1, or the ID is missing from the answer).
    /// </summary>
    Unavailable,
}