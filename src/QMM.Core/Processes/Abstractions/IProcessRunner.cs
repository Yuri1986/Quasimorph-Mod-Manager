using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;

namespace QMM.Core.Processes.Abstractions;

/// <summary>
/// Starts child processes, streams their output line by line and reports the exit code.
/// </summary>
public interface IProcessRunner
{
    /// <summary>
    /// Runs the process described by <paramref name="request" /> to completion.
    /// </summary>
    /// <param name="request">What to start.</param>
    /// <param name="onOutput">
    /// Called once per output line, in the order the lines are read. Calls never overlap, even though standard output
    /// and standard error are read at the same time. May be called on any thread.
    /// </param>
    /// <param name="cancellationToken">Kills the process and its children when cancelled.</param>
    /// <returns>The process exit code.</returns>
    /// <exception cref="ProcessStartException">The process couldn't be started.</exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="cancellationToken" /> was cancelled; the process tree has been killed.
    /// </exception>
    Task<int> RunAsync(
        ProcessRequest request,
        Action<ProcessOutputLine>? onOutput,
        CancellationToken cancellationToken);
}