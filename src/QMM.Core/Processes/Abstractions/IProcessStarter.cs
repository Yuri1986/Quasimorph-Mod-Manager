using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;

namespace QMM.Core.Processes.Abstractions;

/// <summary>
/// Starts child processes that keep running on their own, such as the game, a browser or an uninstaller. Unlike
/// <see cref="IProcessRunner" />, nothing is redirected: the child's output isn't read, it doesn't depend on QMM's
/// pipes, and it may outlive QMM.
/// </summary>
public interface IProcessStarter
{
    /// <summary>
    /// Starts the process described by <paramref name="request" /> and returns without waiting for it.
    /// </summary>
    /// <param name="request">What to start.</param>
    /// <param name="cancellationToken">Checked before the start; the started process is never killed by it.</param>
    /// <returns>A handle that reports the process's exit. Disposing it leaves the process running.</returns>
    /// <exception cref="ProcessStartException">The process couldn't be started.</exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="cancellationToken" /> was cancelled before the start; nothing was started.
    /// </exception>
    Task<IStartedProcess> StartAsync(ProcessRequest request, CancellationToken cancellationToken);
}