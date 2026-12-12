using QMM.Core.Queue.Models;

namespace QMM.Core.Queue.Abstractions;

/// <summary>
/// Runs the download queue (spec "Install path", steps 1–9, for Workshop items): fresh details from Steam, one batched
/// SteamCMD call, then the install path for each item. Installed items leave the queue; failed ones stay, marked with
/// the reason. The caller has already passed the operation guard.
/// </summary>
public interface IDownloadQueueRunner
{
    /// <summary>
    /// Downloads and installs every Workshop entry in the queue.
    /// </summary>
    /// <param name="progress">Receives a short description of the current step, for example "Installing Double
    /// Backpack Size".</param>
    /// <param name="cancellationToken">Stops SteamCMD and the install in progress; the queue keeps the remaining
    /// entries.</param>
    /// <returns>What the run did. A run that <paramref name="cancellationToken" /> cancelled doesn't throw: it returns
    /// what it did before the cancel, with <see cref="QueueRunCompletion.Cancelled" />.</returns>
    Task<QueueRunResult> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default);
}