namespace QMM.Core.GitHub.Models;

/// <summary>
/// Which releases count as the newest one of a repository.
/// </summary>
public enum GitHubReleaseChannel
{
    /// <summary>
    /// Only full releases: GitHub's "latest release".
    /// </summary>
    Stable,

    /// <summary>
    /// Pre-releases too: the newest published release of either kind.
    /// </summary>
    IncludingPrereleases,
}