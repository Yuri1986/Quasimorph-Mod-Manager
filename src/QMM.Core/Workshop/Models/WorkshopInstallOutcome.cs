using QMM.Core.Installation.Models;

namespace QMM.Core.Workshop.Models;

/// <summary>
/// How the download and install of one Workshop item ended.
/// </summary>
/// <param name="Id">The Workshop ID.</param>
/// <param name="Title">The item's title (fresh from Steam when known).</param>
/// <param name="Status">Installed, cancelled or failed.</param>
/// <param name="Error">Why it failed, for <see cref="InstallOutcomeStatus.Failed" />.</param>
/// <param name="Warnings">The installer's warnings, for an installed item.</param>
public sealed record WorkshopInstallOutcome(
    ulong Id,
    string Title,
    InstallOutcomeStatus Status,
    string? Error,
    IReadOnlyList<string> Warnings)
{
    /// <summary>
    /// The error of an item that failed when SteamCMD gave no reason.
    /// </summary>
    public const string NoDownloadReason = "SteamCMD didn't download it.";
}