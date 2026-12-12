using QMM.Core.Queue.Exceptions;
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
    /// <returns>What the run did.</returns>
    /// <exception cref="QueueRunCancelledException"><paramref name="cancellationToken" /> was cancelled; the exception's
    /// <see cref="QueueRunCancelledException.Result" /> holds what the run did before the cancel, and its inner
    /// exception is the original cancellation.</exception>
    Task<QueueRunResult> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default);
}