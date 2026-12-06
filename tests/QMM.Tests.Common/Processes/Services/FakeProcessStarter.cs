using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Models;

namespace QMM.Tests.Common.Processes.Services;

/// <summary>
/// <see cref="IProcessStarter" /> that plays back scripted starts in order and records every request and handle.
/// </summary>
public sealed class FakeProcessStarter : IProcessStarter
{
    private readonly Queue<Func<FakeStartedProcess>> _starts = new();
    private readonly List<ProcessRequest> _requests = [];
    private readonly List<FakeStartedProcess> _started = [];

    /// <summary>
    /// Every request received so far, in order, including those whose start failed.
    /// </summary>
    public IReadOnlyList<ProcessRequest> Requests => _requests;

    /// <summary>
    /// Every handle returned so far, in order.
    /// </summary>
    public IReadOnlyList<FakeStartedProcess> Started => _started;

    /// <summary>
    /// Queues a start whose process has already exited with <paramref name="exitCode" />.
    /// </summary>
    public FakeProcessStarter Enqueue(int exitCode)
    {
        _starts.Enqueue(() => new FakeStartedProcess().Exit(exitCode));
        return this;
    }

    /// <summary>
    /// Queues a start whose process keeps running until the returned handle's <see cref="FakeStartedProcess.Exit" />.
    /// </summary>
    public FakeStartedProcess EnqueueRunning()
    {
        var process = new FakeStartedProcess();
        _starts.Enqueue(() => process);
        return process;
    }

    /// <summary>
    /// Queues a start that fails with <paramref name="exception" />.
    /// </summary>
    public FakeProcessStarter EnqueueFailure(Exception exception)
    {
        _starts.Enqueue(() => throw exception);
        return this;
    }

    /// <inheritdoc />
    public Task<IStartedProcess> StartAsync(ProcessRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        _requests.Add(request);

        if (!_starts.TryDequeue(out var start))
        {
            throw new InvalidOperationException($"No scripted start left for {request.FileName}.");
        }

        var process = start();
        _started.Add(process);
        return Task.FromResult<IStartedProcess>(process);
    }
}