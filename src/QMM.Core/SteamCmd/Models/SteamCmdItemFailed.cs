namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// The item wasn't downloaded.
/// </summary>
/// <param name="Id">The Workshop item ID.</param>
/// <param name="Error">Why the download failed.</param>
/// <param name="SteamReason">
/// The reason SteamCMD gave in its error line (<c>ERROR! Download item &lt;id&gt; failed (&lt;reason&gt;).</c>), or
/// <see langword="null" /> when it gave none (a failure QMM found itself).
/// </param>
public sealed record SteamCmdItemFailed(ulong Id, string Error, string? SteamReason = null) : SteamCmdItemResult(Id)
{
    /// <summary>
    /// The reason SteamCMD gives for an item Steam answered with "Busy": a temporary state on Steam's side.
    /// </summary>
    public const string BusyReason = "Busy";

    /// <summary>
    /// Whether the download failed because Steam was busy.
    /// </summary>
    public bool IsBusy => string.Equals(SteamReason, BusyReason, StringComparison.Ordinal);
}