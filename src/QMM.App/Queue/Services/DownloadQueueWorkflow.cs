using QMM.App.Dialogs.Abstractions;
using QMM.App.Import.Abstractions;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Queue.Abstractions;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.App.Queue.Services;

/// <summary>
/// <see cref="IDownloadQueueWorkflow" /> on the operation guard, the operation tracker, <see cref="IDownloadQueueRunner" />
/// for the Workshop entries and <see cref="IGitHubQueueRunner" /> for the GitHub entries, which run after the one-time
/// trust notice. A queue with only GitHub entries needs the Install operation's settings (no SteamCMD). Failures are
/// shown in an error dialog, warnings alone in a message.
/// </summary>
public sealed class DownloadQueueWorkflow : IDownloadQueueWorkflow
{
    /// <summary>
    /// The title of the error shown when nothing was installed.
    /// </summary>
    public const string FailedTitle = "Download queue failed";

    /// <summary>
    /// The title of the summary shown when some items failed or the installer has warnings.
    /// </summary>
    public const string SummaryTitle = "Download queue finished";

    private static readonly string Paragraph = Environment.NewLine + Environment.NewLine;

    private readonly IOperationGuard _guard;
    private readonly IOperationTracker _tracker;
    private readonly IDownloadQueueRunner _runner;
    private readonly IGitHubQueueRunner _gitHubRunner;
    private readonly IDownloadQueue _queue;
    private readonly ITrustNotice _trustNotice;
    private readonly IDialogService _dialogs;

    public DownloadQueueWorkflow(
        IOperationGuard guard,
        IOperationTracker tracker,
        IDownloadQueueRunner runner,
        IGitHubQueueRunner gitHubRunner,
        IDownloadQueue queue,
        ITrustNotice trustNotice,
        IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(gitHubRunner);
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(trustNotice);
        ArgumentNullException.ThrowIfNull(dialogs);
        _guard = guard;
        _tracker = tracker;
        _runner = runner;
        _gitHubRunner = gitHubRunner;
        _queue = queue;
        _trustNotice = trustNotice;
        _dialogs = dialogs;
    }

    /// <inheritdoc />
    public async Task<QueueRunResult?> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        await _queue.LoadAsync(cancellationToken);
        var hasGitHub = _queue.Entries.Any(entry => entry.Source is GitHubModSource);
        var gitHubOnly = hasGitHub && _queue.Entries.All(entry => entry.Source is GitHubModSource);
        if (await _guard.EnsureAsync(gitHubOnly ? Operation.Install : Operation.DownloadQueue, cancellationToken) != GuardDecision.Proceed)
        {
            return null;
        }

        QueueRunResult result;
        using (_tracker.Begin("Downloading the queue"))
        {
            result = gitHubOnly ? QueueRunResult.Empty : await _runner.RunAsync(progress, cancellationToken);
            if (hasGitHub && await _trustNotice.AcknowledgeAsync(cancellationToken))
            {
                result = Combine(result, await _gitHubRunner.RunAsync(progress, cancellationToken));
            }
        }

        if (result.Failures.Count > 0)
        {
            var failures = string.Join(Paragraph, result.Failures.Select(failure => $"{failure.Title}: {failure.Error}"));
            var total = result.Installed.Count + result.Failures.Count + result.Cancelled.Count;
            var text = result.Installed.Count == 0
                ? failures
                : $"Installed {result.Installed.Count} of {total} mods. These failed and stay in the queue:{Paragraph}{failures}";
            if (result.Warnings.Count > 0)
            {
                text += Paragraph + string.Join(Paragraph, result.Warnings);
            }

            await _dialogs.ShowErrorAsync(result.Installed.Count == 0 ? FailedTitle : SummaryTitle, text, ["Close"]);
        }
        else if (result.Warnings.Count > 0)
        {
            await _dialogs.ShowMessageAsync(SummaryTitle, string.Join(Paragraph, result.Warnings));
        }

        return result;
    }

    private static QueueRunResult Combine(QueueRunResult first, QueueRunResult second) => new(
        [.. first.Installed, .. second.Installed],
        [.. first.Failures, .. second.Failures],
        [.. first.Cancelled, .. second.Cancelled],
        [.. first.Warnings, .. second.Warnings]);
}