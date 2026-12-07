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
}