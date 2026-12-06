using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;

namespace QMM.Core.Processes.Abstractions;

/// <summary>
/// Starts a process that keeps running on its own and watches it briefly for an early exit, so a launcher can report a
/// program that failed right away.
/// </summary>
public interface IEarlyExitWatcher
{
    /// <summary>
    /// Starts <paramref name="request" /> through <see cref="IProcessStarter" /> and waits up to
    /// <paramref name="wait" /> for it to exit. The process keeps running afterwards, also when the wait is cancelled.
    /// </summary>
    /// <returns>The exit code when the process exited within <paramref name="wait" />; otherwise <see langword="null" />.</returns>
    /// <exception cref="ProcessStartException">The process couldn't be started.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<int?> StartAndWatchAsync(ProcessRequest request, TimeSpan wait, CancellationToken cancellationToken);
}