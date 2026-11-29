using QMM.Core.Queue.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// Installs the GitHub entries of the download queue (spec "From GitHub"): the release (a pinned entry's own tag),
/// the asset by the remembered pattern, the download into staging, the archive steps, then the install path.
/// Installed entries leave the queue; failed ones stay, marked with the reason. The caller has already passed the
/// operation guard and the trust notice.
/// </summary>
public interface IGitHubQueueRunner
{
    /// <summary>
    /// Downloads and installs every GitHub entry in the queue, one after another.
    /// </summary>
    /// <param name="progress">Receives a short description of the current step.</param>
    /// <param name="cancellationToken">Stops the download or install in progress; the queue keeps the rest.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<QueueRunResult> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default);
}
