namespace QMM.Core.WorkshopBrowser.Models;

/// <summary>
/// A message a page script posted to QMM: <c>{type, id, title, url}</c> (spec "In-page badges", JS → C#). The browser
/// window reads <see cref="UrlChangedType" />; the page script (F20) adds the others.
/// </summary>
/// <param name="Type">The message type.</param>
/// <param name="Id">The Workshop ID, when the message has a valid one (<c>^\d{6,12}$</c>).</param>
/// <param name="Title">The title, for display only.</param>
/// <param name="Url">The page address, when the message has an absolute http(s) URL.</param>
public sealed record WorkshopPageMessage(string Type, ulong? Id, string? Title, Uri? Url)
{
    /// <summary>
    /// The page changed its address without loading a new document (History API).
    /// </summary>
    public const string UrlChangedType = "url";
}