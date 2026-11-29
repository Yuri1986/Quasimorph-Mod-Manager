namespace QMM.Core.GitHub.Models;

/// <summary>
/// Which file of a release to install, as far as it can be decided without asking.
/// </summary>
/// <param name="Asset">The archive to install, when one is clear.</param>
/// <param name="UseZipball">Whether the repository's source archive is to be installed (remembered earlier).</param>
/// <param name="Candidates">When nothing is clear: the release's archives to choose from (empty when it has none,
/// which means offering the source archive).</param>
public sealed record GitHubAssetSelection(GitHubReleaseAsset? Asset, bool UseZipball, IReadOnlyList<GitHubReleaseAsset> Candidates)
{
    /// <summary>
    /// Whether the user has to choose (several archives) or confirm the source archive (none).
    /// </summary>
    public bool NeedsUser => Asset is null && !UseZipball;
}
