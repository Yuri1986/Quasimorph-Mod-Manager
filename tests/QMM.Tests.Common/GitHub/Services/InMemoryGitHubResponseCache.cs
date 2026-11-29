using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;

namespace QMM.Tests.Common.GitHub.Services;

/// <summary>
/// <see cref="IGitHubResponseCache" /> in memory.
/// </summary>
public sealed class InMemoryGitHubResponseCache : IGitHubResponseCache
{
    /// <summary>
    /// The cached answers by URL.
    /// </summary>
    public Dictionary<string, GitHubCacheEntry> Entries { get; } = [];

    /// <inheritdoc />
    public Task<GitHubCacheEntry?> GetAsync(string url, CancellationToken cancellationToken = default) =>
        Task.FromResult(Entries.GetValueOrDefault(url));

    /// <inheritdoc />
    public Task SetAsync(string url, GitHubCacheEntry entry, CancellationToken cancellationToken = default)
    {
        Entries[url] = entry;
        return Task.CompletedTask;
    }
}
