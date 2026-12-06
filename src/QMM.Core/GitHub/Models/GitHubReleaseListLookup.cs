using System.Diagnostics.CodeAnalysis;

namespace QMM.Core.GitHub.Models;

/// <summary>
/// The answer to a request for a repository's releases: the published ones, or why there are none.
/// </summary>
/// <param name="Releases">The published releases (no drafts), newest first, when the request succeeded.</param>
/// <param name="Error">Why it didn't, otherwise.</param>
public sealed record GitHubReleaseListLookup(IReadOnlyList<GitHubRelease>? Releases, GitHubApiError? Error)
{
    /// <summary>
    /// Whether <see cref="Releases" /> is set.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Releases))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Releases is not null;

    /// <summary>
    /// The published releases.
    /// </summary>
    public static GitHubReleaseListLookup Found(IReadOnlyList<GitHubRelease> releases) => new(releases, null);

    /// <summary>
    /// A failed request.
    /// </summary>
    public static GitHubReleaseListLookup Failed(GitHubApiError error) => new(null, error);
}