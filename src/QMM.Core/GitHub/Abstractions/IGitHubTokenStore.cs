using QMM.Core.Settings.Abstractions;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// The optional GitHub token (spec "Settings", GitHub token), kept with OS protection, never in
/// <c>settings.json</c> and never logged.
/// </summary>
public interface IGitHubTokenStore : IGitHubTokenStatus
{
    /// <summary>
    /// The token, or <see langword="null" /> when none is stored.
    /// </summary>
    string? Get();

    /// <summary>
    /// Stores <paramref name="token" /> (trimmed); an empty value clears the token.
    /// </summary>
    /// <exception cref="IOException">The token couldn't be stored.</exception>
    /// <exception cref="UnauthorizedAccessException">The token couldn't be stored.</exception>
    void Set(string token);

    /// <summary>
    /// Deletes the token.
    /// </summary>
    /// <exception cref="IOException">The token couldn't be deleted.</exception>
    /// <exception cref="UnauthorizedAccessException">The token couldn't be deleted.</exception>
    void Clear();
}
