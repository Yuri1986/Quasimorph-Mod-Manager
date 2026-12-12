namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// SteamCMD downloaded the item.
/// </summary>
/// <param name="Id">The Workshop item ID.</param>
/// <param name="Path">The folder SteamCMD reported (or wrote) for the item.</param>
public sealed record SteamCmdItemDownloaded(ulong Id, string Path) : SteamCmdItemResult(Id);