namespace QMM.Core.WorkshopBrowser.Models;

/// <summary>
/// What a page script's message is about (its <c>type</c>, spec "In-page badges", JS → C#).
/// </summary>
public enum WorkshopPageMessageType
{
    /// <summary>
    /// <c>url</c>: the page changed its address without loading a new document (History API).
    /// </summary>
    UrlChanged,

    /// <summary>
    /// <c>add</c>: the user clicked "Add" on a tile or "Add to queue" on a detail page's banner.
    /// </summary>
    Add,

    /// <summary>
    /// <c>remove</c>: the user clicked "– Queued": take the item off the queue.
    /// </summary>
    Remove,

    /// <summary>
    /// <c>required</c>: a detail page's "Required items" (spec "Required items").
    /// </summary>
    RequiredItems,

    /// <summary>
    /// <c>notiles</c>: a browse or hub page shows no item tiles, so the script's selectors may be broken.
    /// </summary>
    NoTiles,

    /// <summary>
    /// <c>error</c>: the page script failed while it drew its badges or banner; the page itself keeps working.
    /// </summary>
    ScriptError,
}