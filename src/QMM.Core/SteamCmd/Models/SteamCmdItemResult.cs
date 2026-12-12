namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// The outcome of downloading one Workshop item: <see cref="SteamCmdItemDownloaded" /> or
/// <see cref="SteamCmdItemFailed" />.
/// </summary>
/// <param name="Id">The Workshop item ID.</param>
public abstract record SteamCmdItemResult(ulong Id)
{
    /// <summary>
    /// Whether SteamCMD reported the item as downloaded.
    /// </summary>
    public bool IsSuccess => this is SteamCmdItemDownloaded;
}