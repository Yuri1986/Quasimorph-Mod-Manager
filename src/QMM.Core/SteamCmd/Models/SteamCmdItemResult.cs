namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// The outcome of downloading one Workshop item.
/// </summary>
/// <param name="Id">The Workshop item ID.</param>
/// <param name="Path">The folder SteamCMD reported for a downloaded item, or <see langword="null" />.</param>
/// <param name="Error">Why the download failed, or <see langword="null" />.</param>
public sealed record SteamCmdItemResult(ulong Id, string? Path, string? Error)
{
    /// <summary>
    /// Whether SteamCMD reported the item as downloaded.
    /// </summary>
    public bool IsSuccess => Path is not null;
}