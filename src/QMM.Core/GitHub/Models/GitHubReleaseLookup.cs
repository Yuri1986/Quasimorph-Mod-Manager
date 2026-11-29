using System.Diagnostics.CodeAnalysis;

namespace QMM.Core.GitHub.Models;

/// <summary>
/// The answer to a release request: the release, or why there is none.
/// </summary>
/// <param name="Release">The release, when found.</param>
/// <param name="Error">Why it wasn't, otherwise.</param>
public sealed record GitHubReleaseLookup(GitHubRelease? Release, GitHubApiError? Error)
{
    /// <summary>
    /// Whether <see cref="Release" /> is set.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Release))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Release is not null;

    /// <summary>
    /// A found release.
    /// </summary>
    public static GitHubReleaseLookup Found(GitHubRelease release) => new(release, null);

    /// <summary>
    /// A failed request.
    /// </summary>
    public static GitHubReleaseLookup Failed(GitHubApiError error) => new(null, error);
}
