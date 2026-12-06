namespace QMM.Core.Processes.Abstractions;

/// <summary>
/// A process started by <see cref="IProcessStarter" />. Disposing the handle releases it without killing the process.
/// </summary>
public interface IStartedProcess : IDisposable
{
    /// <summary>
    /// Waits until the process exits.
    /// </summary>
    /// <param name="cancellationToken">Stops waiting; the process keeps running.</param>
    /// <returns>The process exit code.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<int> WaitForExitAsync(CancellationToken cancellationToken);
}