namespace QMM.Core.Workshop.Abstractions;

/// <summary>
/// What QMM knows about Steam Community addresses: the host, the item detail pages and the item ID in them, and the
/// addresses it builds. The ID rules differ on purpose between typed input and the Workshop browser, so each has its
/// own method.
/// </summary>
public interface IWorkshopUrls
{
    /// <summary>
    /// Whether <paramref name="uri" /> is an absolute address on <c>steamcommunity.com</c> or
    /// <c>www.steamcommunity.com</c> (any case). The scheme isn't checked.
    /// </summary>
    bool IsSteamCommunityHost(Uri uri);

    /// <summary>
    /// Whether the path of <paramref name="uri" /> is an item detail page: <c>/sharedfiles/filedetails</c> or
    /// <c>/workshop/filedetails</c>, compared without case and without the slashes around it. The host isn't checked.
    /// </summary>
    bool IsDetailPath(Uri uri);

    /// <summary>
    /// The item ID of a typed Workshop item address: a Steam Community detail page whose first <c>id=</c> parameter
    /// (taken as written, not unescaped) passes <see cref="TryParseItemId" />. Parameters without <c>=</c> are skipped.
    /// </summary>
    bool TryGetItemId(Uri uri, out ulong id);

    /// <summary>
    /// The item ID the Workshop browser reads from the page it shows: the first <c>id</c> parameter of the query, on
    /// any path, with name and value unescaped, that passes <see cref="TryParsePageItemId" />. A parameter without
    /// <c>=</c> counts with an empty value. The host isn't checked.
    /// </summary>
    bool TryGetPageItemId(Uri uri, out ulong id);

    /// <summary>
    /// A typed Workshop ID: one or more ASCII digits, above zero.
    /// </summary>
    bool TryParseItemId(string text, out ulong id);

    /// <summary>
    /// A Workshop ID from a Steam page or the page script: 6 to 12 ASCII digits.
    /// </summary>
    bool TryParsePageItemId(string text, out ulong id);

    /// <summary>
    /// The item's detail page: <c>https://steamcommunity.com/sharedfiles/filedetails/?id=&lt;id&gt;</c>.
    /// </summary>
    Uri DetailPage(ulong id);

    /// <summary>
    /// The item's change notes: <c>https://steamcommunity.com/sharedfiles/filedetails/changelog/&lt;id&gt;</c>.
    /// </summary>
    Uri ChangeNotesPage(ulong id);
}