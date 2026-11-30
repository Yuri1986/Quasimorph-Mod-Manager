namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// Asks the user what to do when GitHub's rate limit is used up during a mod update check (spec "Mod updates",
/// Check details): wait until it resets, or stop the remaining GitHub checks.
/// </summary>
public interface IGitHubRateLimitPrompt
{
    /// <summary>
    /// Shows the prompt with a countdown to <paramref name="resetAt" />.
    /// </summary>
    /// <returns><see langword="true" /> once <paramref name="resetAt" /> has passed when the user chose to wait (or let
    /// the countdown run out); <see langword="false" /> when they chose to stop.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<bool> WaitForResetAsync(DateTimeOffset resetAt, CancellationToken cancellationToken = default);
}