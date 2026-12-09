using Microsoft.Extensions.Logging;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubQueueRunner" />: each GitHub entry through <see cref="IGitHubReleaseInstaller" />, one after
/// another. An installed entry leaves the queue, a failed one stays marked with the reason, and a cancelled one stays
/// queued. An entry that fails doesn't stop the others. The entry being installed shows as downloading
/// (<see cref="IQueueActivity" />).
/// </summary>
public sealed class GitHubQueueRunner : IGitHubQueueRunner
{
    private readonly IDownloadQueue _queue;
    private readonly IGitHubReleaseInstaller _releaseInstaller;
    private readonly IQueueActivity _activity;
    private readonly ILogger<GitHubQueueRunner> _logger;

    public GitHubQueueRunner(
        IDownloadQueue queue,
        IGitHubReleaseInstaller releaseInstaller,
        IQueueActivity activity,
        ILogger<GitHubQueueRunner> logger)
    {
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(releaseInstaller);
        ArgumentNullException.ThrowIfNull(activity);
        ArgumentNullException.ThrowIfNull(logger);
        _queue = queue;
        _releaseInstaller = releaseInstaller;
        _activity = activity;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<QueueRunResult> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        await _queue.LoadAsync(cancellationToken).ConfigureAwait(false);
        var entries = _queue.Entries.Where(entry => entry.Source is GitHubModSource).ToList();
        if (entries.Count == 0)
        {
            return QueueRunResult.Empty;
        }

        var installed = new List<string>();
        var failures = new List<InstallFailure>();
        var cancelled = new List<string>();
        var warnings = new List<string>();
        foreach (var entry in entries)
        {
            var source = (GitHubModSource)entry.Source;
            var name = source.FullName;
            _activity.Set([entry.Key], QueueEntryActivity.Downloading);
            var outcome = await _releaseInstaller.InstallAsync(source, progress, cancellationToken).ConfigureAwait(false);
            installed.AddRange(outcome.Installed);
            warnings.AddRange(outcome.Warnings);
            switch (outcome.Status)
            {
                case InstallOutcomeStatus.Installed:
                    await _queue.RemoveAsync([entry.Key], CancellationToken.None).ConfigureAwait(false);
                    break;
                case InstallOutcomeStatus.Cancelled:
                    if (_logger.IsEnabled(LogLevel.Information))
                    {
                        _logger.LogInformation("Cancelled installing {Repository}; it stays queued", name);
                    }

                    cancelled.Add(entry.DisplayTitle);
                    await _queue.MarkQueuedAsync(entry.Key, CancellationToken.None).ConfigureAwait(false);
                    break;
                default:
                    var error = outcome.Error ?? string.Empty;
                    // The release installer logged the failure where it happened.
                    if (_logger.IsEnabled(LogLevel.Debug))
                    {
                        _logger.LogDebug("GitHub entry {QueueItem} failed: {Error}", name, error);
                    }

                    failures.Add(new InstallFailure(entry.DisplayTitle, error));
                    await _queue.MarkFailedAsync(entry.Key, error, CancellationToken.None).ConfigureAwait(false);
                    break;
            }

            _activity.Clear(entry.Key);
        }

        return new QueueRunResult(installed, failures, cancelled, warnings);
    }
}