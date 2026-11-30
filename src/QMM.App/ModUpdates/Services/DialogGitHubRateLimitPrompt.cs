using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.Threading.Abstractions;
using QMM.Core.GitHub.Abstractions;

namespace QMM.App.ModUpdates.Services;

/// <summary>
/// <see cref="IGitHubRateLimitPrompt" /> that shows <see cref="GitHubRateLimitDialogViewModel" />. After Wait it
/// waits out the rest of the countdown in the background, plus a short margin because GitHub's reset time is rounded
/// to the second.
/// </summary>
public sealed class DialogGitHubRateLimitPrompt(
    IDialogService dialogs,
    TimeProvider time,
    IUiDispatcher dispatcher,
    ILogger<DialogGitHubRateLimitPrompt> logger) : IGitHubRateLimitPrompt
{
    /// <summary>
    /// The extra wait after the reset time.
    /// </summary>
    public static readonly TimeSpan ResetMargin = TimeSpan.FromSeconds(2);

    /// <inheritdoc />
    public async Task<bool> WaitForResetAsync(DateTimeOffset resetAt, CancellationToken cancellationToken = default)
    {
        if (resetAt <= time.GetUtcNow())
        {
            // Nothing to count down: the limit has already reset (or the clocks differ a little).
            await Task.Delay(ResetMargin, time, cancellationToken);
            return true;
        }

        bool wait;
        using (var dialog = new GitHubRateLimitDialogViewModel(resetAt, time, dispatcher))
        {
            wait = await dialogs.ShowDialogAsync(dialog);
        }

        if (!wait)
        {
            logger.LogInformation("Stopped the GitHub update checks at the rate limit");
            return false;
        }

        var left = resetAt - time.GetUtcNow();
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Waiting for the GitHub rate limit to reset at {ResetAt}", resetAt);
        }

        await Task.Delay((left > TimeSpan.Zero ? left : TimeSpan.Zero) + ResetMargin, time, cancellationToken);
        return true;
    }
}