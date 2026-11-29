using QMM.Core.GitHub.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// GitHub API answers by request URL, with their <c>ETag</c>, kept in <c>&lt;AppData&gt;/github-cache.json</c> across
/// runs. A cache: a file that can't be read is set aside and the cache starts empty. Thread-safe.
/// </summary>
public interface IGitHubResponseCache
{
    /// <summary>
    /// The cached answer for <paramref name="url" />, or <see langword="null" />.
    /// </summary>
    Task<GitHubCacheEntry?> GetAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Remembers <paramref name="entry" /> for <paramref name="url" />. A failed save is logged, not thrown.
    /// </summary>
    Task SetAsync(string url, GitHubCacheEntry entry, CancellationToken cancellationToken = default);
}
