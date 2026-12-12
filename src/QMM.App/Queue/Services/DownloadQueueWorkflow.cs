using System.Runtime.ExceptionServices;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Import.Abstractions;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Queue.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Exceptions;
using QMM.Core.Queue.Models;

namespace QMM.App.Queue.Services;

/// <summary>
/// <see cref="IDownloadQueueWorkflow" /> on the operation guard, the operation tracker, <see cref="IDownloadQueueRunner" />
/// for the Workshop entries and <see cref="IGitHubQueueRunner" /> for the GitHub entries, which run when the one-time
/// trust notice, asked before the run starts, was accepted. A queue with only GitHub entries needs the Install operation's settings (no SteamCMD). Failures are
/// shown in an error dialog, warnings alone in a message. A cancelled run (<see cref="QueueRunCancelledException" /> from
/// the Workshop runner, or a cancel during the GitHub entries) shows them too, under <see cref="StoppedTitle" />, for
/// what it did before the cancel (the GitHub entries don't start after a cancelled Workshop run), then rethrows the
/// cancellation. Every cancel of the caller's token, wherever it lands (loading the queue, the guard, the trust notice
/// or either runner), is logged here once, as the user's stop of the run. While it runs, every entry the run will download shows as
/// waiting (<see cref="IQueueActivity" />) and each step carries the time since the run started.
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

    /// <summary>
    /// The title of the summary of a cancelled run, when some items failed or the installer has warnings, whether or not
    /// anything was installed.
    /// </summary>
    public const string StoppedTitle = "Download queue stopped";

    private readonly IOperationGuard _guard;
    private readonly IOperationTracker _tracker;
    private readonly IDownloadQueueRunner _runner;
    private readonly IGitHubQueueRunner _gitHubRunner;
    private readonly IDownloadQueue _queue;
    private readonly ITrustNotice _trustNotice;
    private readonly IBatchResultReporter _reporter;
    private readonly IQueueActivity _activity;
    private readonly IElapsedProgressFactory _elapsed;
    private readonly ILogger<DownloadQueueWorkflow> _logger;

    public DownloadQueueWorkflow(
        IOperationGuard guard,
        IOperationTracker tracker,
        IDownloadQueueRunner runner,
        IGitHubQueueRunner gitHubRunner,
        IDownloadQueue queue,
        ITrustNotice trustNotice,
        IBatchResultReporter reporter,
        IQueueActivity activity,
        IElapsedProgressFactory elapsed,
        ILogger<DownloadQueueWorkflow> logger)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(gitHubRunner);
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(trustNotice);
        ArgumentNullException.ThrowIfNull(reporter);
        ArgumentNullException.ThrowIfNull(activity);
        ArgumentNullException.ThrowIfNull(elapsed);
        ArgumentNullException.ThrowIfNull(logger);
        _guard = guard;
        _tracker = tracker;
        _runner = runner;
        _gitHubRunner = gitHubRunner;
        _queue = queue;
        _trustNotice = trustNotice;
        _reporter = reporter;
        _activity = activity;
        _elapsed = elapsed;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<QueueRunResult?> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        try
        {
            return await RunStoppableAsync(progress, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The one place a stop of the whole run is logged; the caller still learns of it.
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Stopped the download queue; the entries it didn't finish stay queued");
            }

            throw;
        }
    }

    private async Task<QueueRunResult?> RunStoppableAsync(IProgress<string>? progress, CancellationToken cancellationToken)
    {
        await _queue.LoadAsync(cancellationToken);
        var hasGitHub = _queue.Entries.Any(entry => entry.Source is GitHubModSource);
        var gitHubOnly = hasGitHub && _queue.Entries.All(entry => entry.Source is GitHubModSource);
        if (await _guard.EnsureAsync(gitHubOnly ? Operation.Install : Operation.DownloadQueue, cancellationToken) != GuardDecision.Proceed)
        {
            return null;
        }

        // Asked before the run starts, so the busy indicator doesn't run while the notice waits for the user. A queue
        // with only GitHub entries has nothing to run when it is declined: no summary and no notice.
        var runGitHub = hasGitHub && await _trustNotice.AcknowledgeAsync(cancellationToken);
        if (gitHubOnly && !runGitHub)
        {
            return null;
        }

        QueueRunResult result;
        OperationCanceledException? cancelled = null;
        using (_tracker.Begin("Downloading the queue"))
        {
            using var timed = progress is null ? null : _elapsed.Start(progress);
            _activity.Set(
                _queue.Entries
                    .Where(entry => entry.Source is GitHubModSource ? runGitHub : !gitHubOnly && entry.WorkshopId is not null)
                    .Select(entry => entry.Key),
                QueueEntryActivity.Waiting);
            try
            {
                (result, cancelled) = gitHubOnly ? (QueueRunResult.Empty, null) : await RunWorkshopAsync(timed, cancellationToken);
                if (runGitHub && cancelled is null)
                {
                    (result, cancelled) = await RunGitHubAsync(result, timed, cancellationToken);
                }
            }
            finally
            {
                _activity.ClearAll();
            }
        }

        var total = result.Installed.Count + result.Failures.Count + result.Cancelled.Count;
        await _reporter.ReportAsync(new BatchReport(
            result.Installed.Count,
            $"Installed {result.Installed.Count} of {total} mods. These failed and stay in the queue:",
            cancelled is null ? FailedTitle : StoppedTitle,
            cancelled is null ? SummaryTitle : StoppedTitle,
            [.. result.Failures.Select(failure => new BatchFailure(failure.Title, failure.Error))],
            result.Warnings));

        // The caller still learns that the run was cancelled; the summary above only keeps its results from being lost.
        if (cancelled is not null)
        {
            ExceptionDispatchInfo.Throw(cancelled);
        }

        return result;
    }

    // A cancel during the Workshop entries carries what they did before it.
    private async Task<(QueueRunResult Result, OperationCanceledException? Cancelled)> RunWorkshopAsync(
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        try
        {
            return (await _runner.RunAsync(progress, cancellationToken), null);
        }
        catch (QueueRunCancelledException exception)
        {
            return (exception.Result, exception);
        }
    }

    // A cancel during the GitHub entries keeps the Workshop entries' results.
    private async Task<(QueueRunResult Result, OperationCanceledException? Cancelled)> RunGitHubAsync(
        QueueRunResult workshop,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        try
        {
            return (workshop.Combine(await _gitHubRunner.RunAsync(progress, cancellationToken)), null);
        }
        catch (OperationCanceledException exception) when (cancellationToken.IsCancellationRequested)
        {
            return (workshop, exception);
        }
    }
}