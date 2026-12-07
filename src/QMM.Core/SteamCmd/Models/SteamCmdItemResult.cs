namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// The outcome of downloading one Workshop item.
/// </summary>
/// <param name="Id">The Workshop item ID.</param>
/// <param name="Path">The folder SteamCMD reported for a downloaded item, or <see langword="null" />.</param>
/// <param name="Error">Why the download failed, or <see langword="null" />.</param>
/// <param name="SteamReason">
/// The reason SteamCMD gave in its error line (<c>ERROR! Download item &lt;id&gt; failed (&lt;reason&gt;).</c>), or
/// <see langword="null" /> when it gave none (a success, or a failure QMM found itself).
/// </param>
public sealed record SteamCmdItemResult(ulong Id, string? Path, string? Error, string? SteamReason = null)
{
    /// <summary>
    /// The reason SteamCMD gives for an item Steam answered with "Busy": a temporary state on Steam's side.
    /// </summary>
    public const string BusyReason = "Busy";

    /// <summary>
    /// Whether SteamCMD reported the item as downloaded.
    /// </summary>
    public bool IsSuccess => Path is not null;

    /// <summary>
    /// Whether the download failed because Steam was busy.
    /// </summary>
    public bool IsBusy => !IsSuccess && string.Equals(SteamReason, BusyReason, StringComparison.Ordinal);
}