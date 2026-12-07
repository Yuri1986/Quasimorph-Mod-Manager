using QMM.Core.Installation.Models;

namespace QMM.Core.GitHub.Models;

/// <summary>
/// How installing one repository's release ended.
/// </summary>
/// <param name="Status">Installed, cancelled or failed. A mod pack whose mods partly failed is
/// <see cref="InstallOutcomeStatus.Failed" /> with the installed ones in <paramref name="Installed" />.</param>
/// <param name="Installed">The <c>UniqueModName</c> (or path in the release) of each mod installed.</param>
/// <param name="Error">Why it failed, for <see cref="InstallOutcomeStatus.Failed" />.</param>
/// <param name="Warnings">The installer's warnings.</param>
/// <param name="Tag">The release's tag, when one was found.</param>
/// <param name="UpdatedTitles">On an update, the titles of the group's mods that were really updated (a part of the
/// group whose file choice or duplicate check was cancelled is left out and named in a warning);
/// <see langword="null" /> on a first install, or when no mod was updated.</param>
public sealed record GitHubInstallOutcome(
    InstallOutcomeStatus Status,
    IReadOnlyList<string> Installed,
    string? Error,
    IReadOnlyList<string> Warnings,
    string? Tag,
    IReadOnlyList<string>? UpdatedTitles = null)
{
    /// <summary>
    /// A failure before anything was installed.
    /// </summary>
    public static GitHubInstallOutcome Failed(string error, string? tag = null) =>
        new(InstallOutcomeStatus.Failed, [], error, [], tag);

    /// <summary>
    /// A cancellation; nothing was installed.
    /// </summary>
    public static GitHubInstallOutcome Cancelled(string? tag = null) =>
        new(InstallOutcomeStatus.Cancelled, [], null, [], tag);
}