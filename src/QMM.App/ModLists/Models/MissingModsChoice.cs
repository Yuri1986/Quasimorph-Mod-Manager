namespace QMM.App.ModLists.Models;

/// <summary>
/// The answer to the offer shown after a loaded mod list named mods that aren't installed (spec "Mod lists").
/// </summary>
public enum MissingModsChoice
{
    /// <summary>
    /// Every mod of the list is installed, so nothing was asked.
    /// </summary>
    NothingMissing,

    /// <summary>
    /// Queue for download: the missing mods QMM can download were queued; the list keeps every entry.
    /// </summary>
    QueueForDownload,

    /// <summary>
    /// Remove from list: the missing mods shown are to leave the list; nothing is queued.
    /// </summary>
    RemoveFromList,

    /// <summary>
    /// Not now, OK or the dialog closed: nothing is queued and the list keeps every entry.
    /// </summary>
    Keep,
}