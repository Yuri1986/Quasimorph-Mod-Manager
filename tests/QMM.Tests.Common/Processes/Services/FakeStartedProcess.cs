using QMM.Core.Processes.Abstractions;

namespace QMM.Tests.Common.Processes.Services;

/// <summary>
/// <see cref="IStartedProcess" /> that runs until <see cref="Exit" /> is called and records whether it was disposed.
/// </summary>
public sealed class FakeStartedProcess : IStartedProcess
{
    private readonly TaskCompletionSource<int> _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Whether the handle was disposed.
    /// </summary>
    public bool IsDisposed { get; private set; }

    /// <summary>
    /// Ends the process with <paramref name="exitCode" />.
    /// </summary>
    public FakeStartedProcess Exit(int exitCode)
    {
        _exit.TrySetResult(exitCode);
        return this;
    }

    /// <inheritdoc />
    public Task<int> WaitForExitAsync(CancellationToken cancellationToken) => _exit.Task.WaitAsync(cancellationToken);

    /// <inheritdoc />
    public void Dispose() => IsDisposed = true;
}