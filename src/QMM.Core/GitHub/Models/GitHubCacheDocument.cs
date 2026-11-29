namespace QMM.Core.GitHub.Models;

/// <summary>
/// The content of <c>&lt;AppData&gt;/github-cache.json</c>: cached API answers by request URL.
/// </summary>
/// <param name="Entries">The answers.</param>
public sealed record GitHubCacheDocument(IReadOnlyDictionary<string, GitHubCacheEntry> Entries);
