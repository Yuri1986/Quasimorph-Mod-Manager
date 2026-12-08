namespace QMM.Core.Workshop.Abstractions;

/// <summary>
/// The Steam Community addresses QMM builds for a Workshop item.
/// </summary>
public interface IWorkshopAddresses
{
    /// <summary>
    /// The item's detail page: <c>https://steamcommunity.com/sharedfiles/filedetails/?id=&lt;id&gt;</c>.
    /// </summary>
    Uri DetailPage(ulong id);

    /// <summary>
    /// The item's change notes: <c>https://steamcommunity.com/sharedfiles/filedetails/changelog/&lt;id&gt;</c>.
    /// </summary>
    Uri ChangeNotesPage(ulong id);

    /// <summary>
    /// A Steam user's profile page: <c>https://steamcommunity.com/profiles/&lt;SteamID64&gt;</c>.
    /// </summary>
    Uri ProfilePage(ulong steamId);

    /// <summary>
    /// The profile's public XML summary, which needs no API key:
    /// <c>https://steamcommunity.com/profiles/&lt;SteamID64&gt;/?xml=1</c>.
    /// </summary>
    Uri ProfileXml(ulong steamId);
}