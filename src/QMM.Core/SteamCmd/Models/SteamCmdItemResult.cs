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
    /// The error of an item Steam answered with "Busy" (<c>ERROR! Download item &lt;id&gt; failed (Busy).</c>): a
    /// temporary state on Steam's side.
    /// </summary>
    public const string BusyError = "SteamCMD: download failed (Busy)";

    /// <summary>
    /// Whether SteamCMD reported the item as downloaded.
    /// </summary>
    public bool IsSuccess => Path is not null;

    /// <summary>
    /// Whether the download failed because Steam was busy.
    /// </summary>
    public bool IsBusy => !IsSuccess && string.Equals(Error, BusyError, StringComparison.Ordinal);
}