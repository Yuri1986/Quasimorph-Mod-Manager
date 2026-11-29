using QMM.Core.GitHub.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// Reads releases from the GitHub REST API (spec "From GitHub", Resolve and Rate limits). Each repository's answer
/// is cached with its <c>ETag</c> and asked for again with <c>If-None-Match</c>, so an unchanged release doesn't count
/// against the rate limit. The stored token, if any, is sent; it is never logged.
/// </summary>
public interface IGitHubReleaseClient
{
    /// <summary>
    /// Reads one release of <paramref name="owner" />/<paramref name="repository" />: the one tagged
    /// <paramref name="tag" /> when set (a pinned install), otherwise the newest published one, which is a
    /// pre-release only when <paramref name="includePrerelease" /> is set. Drafts are never returned.
    /// </summary>
    /// <returns>The release, or an error with a message for the user (for example "GitHub rate limit reached, try
    /// again after 14:05.").</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<GitHubReleaseLookup> GetReleaseAsync(
        string owner,
        string repository,
        string? tag,
        bool includePrerelease,
        CancellationToken cancellationToken = default);
}
