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
/// queued. An entry that fails doesn't stop the others.
/// </summary>
public sealed class GitHubQueueRunner(
    IDownloadQueue queue,
    IGitHubReleaseInstaller releaseInstaller,
    ILogger<GitHubQueueRunner> logger) : IGitHubQueueRunner
{
    /// <summary>
    /// The error of a source archive without <c>modmanifest.json</c> (spec "From GitHub", Pick the asset).
    /// </summary>
    public const string NeedsBuildingReason = GitHubReleaseInstaller.NeedsBuildingReason;

    /// <inheritdoc />
    public async Task<QueueRunResult> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        await queue.LoadAsync(cancellationToken);
        var entries = queue.Entries.Where(entry => entry.Source is GitHubModSource).ToList();
        if (entries.Count == 0)
        {
            return QueueRunResult.Empty;
        }

        var installed = new List<string>();
        var failures = new List<QueueItemFailure>();
        var cancelled = new List<string>();
        var warnings = new List<string>();
        foreach (var entry in entries)
        {
            var source = (GitHubModSource)entry.Source;
            var name = $"{source.Owner}/{source.Repo}";
            var outcome = await releaseInstaller.InstallAsync(source, progress, cancellationToken);
            installed.AddRange(outcome.Installed);
            warnings.AddRange(outcome.Warnings);
            switch (outcome.Status)
            {
                case InstallOutcomeStatus.Installed:
                    await queue.RemoveAsync([entry.Key], CancellationToken.None);
                    break;
                case InstallOutcomeStatus.Cancelled:
                    if (logger.IsEnabled(LogLevel.Information))
                    {
                        logger.LogInformation("Cancelled installing {Repository}; it stays queued", name);
                    }

                    cancelled.Add(entry.DisplayTitle);
                    await queue.MarkQueuedAsync(entry.Key, CancellationToken.None);
                    break;
                default:
                    var error = outcome.Error ?? string.Empty;
                    logger.LogWarning("GitHub entry {QueueItem} failed: {Error}", name, error);
                    failures.Add(new QueueItemFailure(entry.DisplayTitle, error));
                    await queue.MarkFailedAsync(entry.Key, error, CancellationToken.None);
                    break;
            }
        }

        return new QueueRunResult(installed, failures, cancelled, warnings);
    }
}