namespace QMM.Core.GitHub.Models;

/// <summary>
/// One cached GitHub API answer.
/// </summary>
/// <param name="ETag">The answer's <c>ETag</c>, sent back as <c>If-None-Match</c>.</param>
/// <param name="Body">The answer's JSON body, used when GitHub replies <c>304 Not Modified</c>.</param>
/// <param name="LastUsedUtc">
/// When the cache last stored or returned the answer, for pruning. Set by the cache; <see langword="null" /> in files
/// written before it existed (an optional field, so older QMM versions still read the file and ignore it).
/// </param>
public sealed record GitHubCacheEntry(string ETag, string Body, DateTimeOffset? LastUsedUtc = null);