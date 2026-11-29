namespace QMM.Core.GitHub.Models;

/// <summary>
/// Why a GitHub API request failed.
/// </summary>
public enum GitHubApiErrorKind
{
    /// <summary>
    /// The repository, or a release of it, doesn't exist (HTTP 404).
    /// </summary>
    NotFound,

    /// <summary>
    /// The rate limit is used up (HTTP 403 with no requests remaining, or 429).
    /// </summary>
    RateLimited,

    /// <summary>
    /// The stored token was refused (HTTP 401).
    /// </summary>
    Unauthorized,

    /// <summary>
    /// Another HTTP error status.
    /// </summary>
    HttpStatus,

    /// <summary>
    /// GitHub couldn't be reached.
    /// </summary>
    Network,

    /// <summary>
    /// GitHub didn't answer in time.
    /// </summary>
    Timeout,

    /// <summary>
    /// The answer couldn't be read.
    /// </summary>
    InvalidResponse,
}
