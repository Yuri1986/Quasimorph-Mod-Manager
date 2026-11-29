namespace QMM.Core.GitHub.Models;

/// <summary>
/// A failed GitHub API request, with a message for the user.
/// </summary>
/// <param name="Kind">What went wrong.</param>
/// <param name="Message">A sentence for the user, for example "GitHub rate limit reached, try again after
/// 14:05.".</param>
/// <param name="ResetAt">For <see cref="GitHubApiErrorKind.RateLimited" />: when the limit resets (UTC), if GitHub
/// said.</param>
public sealed record GitHubApiError(GitHubApiErrorKind Kind, string Message, DateTimeOffset? ResetAt = null);
