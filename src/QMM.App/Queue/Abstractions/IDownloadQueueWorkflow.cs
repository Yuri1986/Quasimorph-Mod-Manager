using QMM.Core.Queue.Models;

namespace QMM.App.Queue.Abstractions;

/// <summary>
/// Mods → Download queue: the operation guard, the operation tracker, the run, and a summary of failures and the
/// installer's warnings (for example missing dependencies). Errors are shown, not thrown.
/// </summary>
public interface IDownloadQueueWorkflow
{
    /// <summary>
    /// Runs the queue if the Download queue operation may start.
    /// </summary>
    /// <param name="progress">Receives the current step.</param>
    /// <param name="cancellationToken">Stops the run; the remaining entries stay queued.</param>
    /// <returns>What the run did, or <see langword="null" /> when the guard refused or a queue of only GitHub
    /// entries was stopped at the trust notice.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled; the summary of
    /// what the run did before the cancel (its failures and warnings, titled "Download queue stopped") was shown first,
    /// and the GitHub entries didn't start when the cancel came during the Workshop entries.</exception>
    Task<QueueRunResult?> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default);
}