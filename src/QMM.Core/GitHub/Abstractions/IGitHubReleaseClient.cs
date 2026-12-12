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
    /// pre-release only on <see cref="GitHubReleaseChannel.IncludingPrereleases" />. Drafts are never returned.
    /// </summary>
    /// <returns>The release, or an error with a message for the user (for example "GitHub rate limit reached, try
    /// again after 14:05.").</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<GitHubReleaseLookup> GetReleaseAsync(
        string owner,
        string repository,
        string? tag,
        GitHubReleaseChannel channel,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the published releases of <paramref name="owner" />/<paramref name="repository" /> (drafts left out),
    /// newest first: the first page of <paramref name="pageSize" /> releases. With
    /// <c>GitHubApiOptions.ReleasesPageSize</c> it is the same request as <see cref="GetReleaseAsync" /> with
    /// pre-releases, so both share its cached answer.
    /// </summary>
    /// <param name="owner">The repository's owner.</param>
    /// <param name="repository">The repository's name.</param>
    /// <param name="pageSize">How many releases to list, 1 to 100 (GitHub's maximum).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The releases, or an error with a message for the user.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<GitHubReleaseListLookup> ListReleasesAsync(
        string owner,
        string repository,
        int pageSize,
        CancellationToken cancellationToken = default);
}