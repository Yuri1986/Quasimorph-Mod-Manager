namespace QMM.Core.GitHub.Models;

/// <summary>
/// One cached GitHub API answer.
/// </summary>
/// <param name="ETag">The answer's <c>ETag</c>, sent back as <c>If-None-Match</c>.</param>
/// <param name="Body">The answer's JSON body, used when GitHub replies <c>304 Not Modified</c>.</param>
public sealed record GitHubCacheEntry(string ETag, string Body);
