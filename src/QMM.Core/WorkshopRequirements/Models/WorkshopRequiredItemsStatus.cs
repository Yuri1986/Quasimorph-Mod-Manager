namespace QMM.Core.WorkshopRequirements.Models;

/// <summary>
/// What reading an item's Workshop page told about its required items.
/// </summary>
public enum WorkshopRequiredItemsStatus
{
    /// <summary>
    /// The page was read; <see cref="WorkshopRequiredItemsLookup.Items" /> lists the required items (possibly none).
    /// </summary>
    Found,

    /// <summary>
    /// Steam answered with its "too many requests" page or HTTP 429. Unknown, never "no requirements".
    /// </summary>
    RateLimited,

    /// <summary>
    /// The page couldn't be read, or it wasn't a Workshop detail page (a removed item, an age check, a stripped page).
    /// Unknown, never "no requirements".
    /// </summary>
    Unknown,
}