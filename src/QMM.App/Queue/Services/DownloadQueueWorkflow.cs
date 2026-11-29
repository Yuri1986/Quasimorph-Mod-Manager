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
public sealed class DownloadQueueWorkflow(
    IOperationGuard guard,
    IOperationTracker tracker,
    IDownloadQueueRunner runner,
    IGitHubQueueRunner gitHubRunner,
    IDownloadQueue queue,
    ITrustNotice trustNotice,
    IDialogService dialogs) : IDownloadQueueWorkflow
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

    /// <inheritdoc />
    public async Task<QueueRunResult?> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        await queue.LoadAsync(cancellationToken);
        var hasGitHub = queue.Entries.Any(entry => entry.Source is GitHubModSource);
        var gitHubOnly = hasGitHub && queue.Entries.All(entry => entry.Source is GitHubModSource);
        if (await guard.EnsureAsync(gitHubOnly ? Operation.Install : Operation.DownloadQueue, cancellationToken) != GuardDecision.Proceed)
        {
            return null;
        }

        QueueRunResult result;
        using (tracker.Begin("Downloading the queue"))
        {
            result = gitHubOnly ? QueueRunResult.Empty : await runner.RunAsync(progress, cancellationToken);
            if (hasGitHub && await trustNotice.AcknowledgeAsync(cancellationToken))
            {
                result = Combine(result, await gitHubRunner.RunAsync(progress, cancellationToken));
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

            await dialogs.ShowErrorAsync(result.Installed.Count == 0 ? FailedTitle : SummaryTitle, text, ["Close"]);
        }
        else if (result.Warnings.Count > 0)
        {
            await dialogs.ShowMessageAsync(SummaryTitle, string.Join(Paragraph, result.Warnings));
        }

        return result;
    }

    private static QueueRunResult Combine(QueueRunResult first, QueueRunResult second) => new(
        [.. first.Installed, .. second.Installed],
        [.. first.Failures, .. second.Failures],
        [.. first.Cancelled, .. second.Cancelled],
        [.. first.Warnings, .. second.Warnings]);
}
