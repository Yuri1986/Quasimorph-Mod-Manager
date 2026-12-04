namespace QMM.Core.ModLists.Models;

/// <summary>
/// One mod of a named mod list, with what QMM needs to download it again on another machine.
/// </summary>
/// <param name="UniqueModName">The mod's UniqueModName, which the game's load order uses.</param>
/// <param name="Title">The title shown when the mod isn't installed.</param>
/// <param name="WorkshopId">The Steam Workshop ID, for a Workshop mod.</param>
/// <param name="GitHubRepository">The GitHub repository as <c>owner/repo</c>, for a GitHub mod.</param>
public sealed record ModListEntry(
    string UniqueModName,
    string? Title = null,
    ulong? WorkshopId = null,
    string? GitHubRepository = null)
{
    /// <summary>
    /// Whether QMM can queue the mod for download.
    /// </summary>
    public bool CanDownload => WorkshopId is not null || GitHubRepository is not null;
}