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
public sealed class DialogGitHubRateLimitPrompt : IGitHubRateLimitPrompt
{
    /// <summary>
    /// The extra wait after the reset time.
    /// </summary>
    public static readonly TimeSpan ResetMargin = TimeSpan.FromSeconds(2);

    private readonly IDialogService _dialogs;
    private readonly TimeProvider _time;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<DialogGitHubRateLimitPrompt> _logger;

    public DialogGitHubRateLimitPrompt(
        IDialogService dialogs,
        TimeProvider time,
        IUiDispatcher dispatcher,
        ILogger<DialogGitHubRateLimitPrompt> logger)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(logger);
        _dialogs = dialogs;
        _time = time;
        _dispatcher = dispatcher;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> WaitForResetAsync(DateTimeOffset resetAt, CancellationToken cancellationToken = default)
    {
        if (resetAt <= _time.GetUtcNow())
        {
            // Nothing to count down: the limit has already reset (or the clocks differ a little).
            await Task.Delay(ResetMargin, _time, cancellationToken);
            return true;
        }

        bool wait;
        using (var dialog = new GitHubRateLimitDialogViewModel(resetAt, _time, _dispatcher))
        {
            wait = await _dialogs.ShowDialogAsync(dialog);
        }

        if (!wait)
        {
            _logger.LogInformation("Stopped the GitHub update checks at the rate limit");
            return false;
        }

        var left = resetAt - _time.GetUtcNow();
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Waiting for the GitHub rate limit to reset at {ResetAt}", resetAt);
        }

        await Task.Delay((left > TimeSpan.Zero ? left : TimeSpan.Zero) + ResetMargin, _time, cancellationToken);
        return true;
    }
}