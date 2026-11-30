namespace QMM.Core.WorkshopBrowser.Models;

/// <summary>
/// A message a page script posted to QMM: <c>{type, id, title, url}</c> (spec "In-page badges", JS → C#). The browser
/// window reads <see cref="UrlChangedType" />; <c>Assets/workshop.js</c> posts the others.
/// </summary>
/// <param name="Type">The message type.</param>
/// <param name="Id">The Workshop ID, when the message has a valid one (<c>^\d{6,12}$</c>).</param>
/// <param name="Title">The title, for display only.</param>
/// <param name="Url">The page address, when the message has an absolute http(s) URL.</param>
/// <param name="RequiredItems">The detail page's "Required items", for a <see cref="RequiredItemsType" /> message
/// (only the entries with a valid ID); <see langword="null" /> when the message has no <c>required</c> list.</param>
public sealed record WorkshopPageMessage(
    string Type,
    ulong? Id,
    string? Title,
    Uri? Url,
    IReadOnlyList<WorkshopRequiredItem>? RequiredItems = null)
{
    /// <summary>
    /// The page changed its address without loading a new document (History API).
    /// </summary>
    public const string UrlChangedType = "url";

    /// <summary>
    /// The user clicked "Add" on a tile or "Add to queue" on a detail page's banner.
    /// </summary>
    public const string AddType = "add";

    /// <summary>
    /// The user clicked "– Queued": take the item off the queue.
    /// </summary>
    public const string RemoveType = "remove";

    /// <summary>
    /// A detail page's "Required items" (spec "Required items").
    /// </summary>
    public const string RequiredItemsType = "required";

    /// <summary>
    /// A browse or hub page shows no item tiles, so the script's selectors may be broken.
    /// </summary>
    public const string NoTilesType = "notiles";
}