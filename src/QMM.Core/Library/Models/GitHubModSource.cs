namespace QMM.Core.Library.Models;

/// <summary>
/// A GitHub release asset; updatable through GitHub Releases.
/// </summary>
/// <param name="Owner">The repository owner.</param>
/// <param name="Repo">The repository name.</param>
/// <param name="AssetPattern">The pattern that picks the release asset.</param>
/// <param name="Tag">The installed release's tag.</param>
/// <param name="PublishedAt">When the installed release was published (UTC).</param>
/// <param name="IncludePrerelease">Whether updates consider prereleases.</param>
/// <param name="Pinned">Whether the mod was installed from one release's URL (<c>.../releases/tag/&lt;tag&gt;</c>), so
/// no updates are offered.</param>
public sealed record GitHubModSource(
    string Owner,
    string Repo,
    string AssetPattern,
    string Tag,
    DateTimeOffset? PublishedAt,
    bool IncludePrerelease,
    bool Pinned = false) : ModSource
{
    /// <inheritdoc />
    public override bool IsUpdatable => true;
}