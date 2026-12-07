using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Models;

namespace QMM.Tests.Common.Processes.Services;

/// <summary>
/// <see cref="IProcessRunner" /> that plays back scripted runs in order and records every request.
/// </summary>
public sealed class ScriptedProcessRunner : IProcessRunner
{
    private readonly Queue<ScriptedRun> _runs = new();
    private readonly List<ProcessRequest> _requests = [];

    /// <summary>
    /// Every request received so far, in order.
    /// </summary>
    public IReadOnlyList<ProcessRequest> Requests => _requests;

    /// <summary>
    /// Queues a run that writes <paramref name="output" /> and exits with <paramref name="exitCode" />.
    /// </summary>
    public ScriptedProcessRunner Enqueue(int exitCode, params ProcessOutputLine[] output)
    {
        _runs.Enqueue(new ScriptedRun(exitCode, output, null, null));
        return this;
    }

    /// <summary>
    /// Queues a run that fails to start with <paramref name="exception" />.
    /// </summary>
    public ScriptedProcessRunner EnqueueFailure(Exception exception)
    {
        _runs.Enqueue(new ScriptedRun(0, [], exception, null));
        return this;
    }

    /// <summary>
    /// Queues a run that keeps running until its cancellation token is cancelled, then ends with an
    /// <see cref="OperationCanceledException" />. <paramref name="started" /> completes when the run starts.
    /// </summary>
    public ScriptedProcessRunner EnqueueUntilCancelled(out Task started)
    {
        var source = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        started = source.Task;
        _runs.Enqueue(new ScriptedRun(0, [], null, source));
        return this;
    }

    /// <inheritdoc />
    public Task<int> RunAsync(
        ProcessRequest request,
        Action<ProcessOutputLine>? onOutput,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        _requests.Add(request);

        if (!_runs.TryDequeue(out var run))
        {
            throw new InvalidOperationException($"No scripted run left for {request.FileName}.");
        }

        if (run.Failure is not null)
        {
            throw run.Failure;
        }

        if (run.Started is not null)
        {
            run.Started.SetResult();
            return RunUntilCancelledAsync(cancellationToken);
        }

        foreach (var line in run.Output)
        {
            cancellationToken.ThrowIfCancellationRequested();
            onOutput?.Invoke(line);
        }

        return Task.FromResult(run.ExitCode);
    }

    private static async Task<int> RunUntilCancelledAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return 0;
    }

    private sealed record ScriptedRun(
        int ExitCode,
        IReadOnlyList<ProcessOutputLine> Output,
        Exception? Failure,
        TaskCompletionSource? Started);
}