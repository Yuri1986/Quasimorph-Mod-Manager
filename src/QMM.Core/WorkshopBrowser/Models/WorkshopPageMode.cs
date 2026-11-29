namespace QMM.Core.WorkshopBrowser.Models;

/// <summary>
/// What kind of Workshop page the browser shows, from its URL (spec "Workshop browser", page mode).
/// </summary>
public enum WorkshopPageMode
{
    /// <summary>
    /// Any other page.
    /// </summary>
    Other,

    /// <summary>
    /// An item page: <c>/sharedfiles/filedetails/?id=&lt;id&gt;</c> or <c>/workshop/filedetails/?id=&lt;id&gt;</c>.
    /// </summary>
    Detail,

    /// <summary>
    /// The Quasimorph browse list: <c>/workshop/browse/?appid=2059170</c>.
    /// </summary>
    Browse,

    /// <summary>
    /// The Quasimorph Workshop hub: <c>/app/2059170/workshop</c>.
    /// </summary>
    Hub,
}