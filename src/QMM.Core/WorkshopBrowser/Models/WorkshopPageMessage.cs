namespace QMM.Core.WorkshopBrowser.Models;

/// <summary>
/// A message a page script posted to QMM: <c>{type, id, title, url}</c> (spec "In-page badges", JS → C#). The browser
/// window reads <see cref="WorkshopPageMessageType.UrlChanged" />; <c>Assets/workshop.js</c> posts the others.
/// </summary>
/// <param name="Type">The message type; a message of any other <c>type</c> is dropped.</param>
/// <param name="Id">The Workshop ID, when the message has a valid one (<c>^\d{6,12}$</c>).</param>
/// <param name="Title">The title, for display only.</param>
/// <param name="Url">The page address, when the message has an absolute http(s) URL.</param>
/// <param name="RequiredItems">The detail page's "Required items", for a <see cref="WorkshopPageMessageType.RequiredItems" /> message
/// (only the entries with a valid ID); <see langword="null" /> when the message has no <c>required</c> list.</param>
public sealed record WorkshopPageMessage(
    WorkshopPageMessageType Type,
    ulong? Id,
    string? Title,
    Uri? Url,
    IReadOnlyList<WorkshopRequiredItem>? RequiredItems = null);