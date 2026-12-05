namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// What Steam said about one requested item.
/// </summary>
public enum WorkshopItemStatus
{
    /// <summary>
    /// The item exists and belongs to Quasimorph.
    /// </summary>
    Ok,

    /// <summary>
    /// Steam returned no details (removed, private or a wrong ID); see <see cref="WorkshopItemLookup.SteamResult" />.
    /// </summary>
    Unavailable,

    /// <summary>
    /// The item belongs to another app and must not be installed.
    /// </summary>
    WrongApp,

    /// <summary>
    /// Steam banned the item (a ban can mean malware); it must not be downloaded. See
    /// <see cref="WorkshopItemLookup.BanReason" />.
    /// </summary>
    Banned,
}