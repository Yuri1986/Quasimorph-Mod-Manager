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
        _runs.Enqueue(new ScriptedRun(exitCode, output, null));
        return this;
    }

    /// <summary>
    /// Queues a run that fails to start with <paramref name="exception" />.
    /// </summary>
    public ScriptedProcessRunner EnqueueFailure(Exception exception)
    {
        _runs.Enqueue(new ScriptedRun(0, [], exception));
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

        foreach (var line in run.Output)
        {
            cancellationToken.ThrowIfCancellationRequested();
            onOutput?.Invoke(line);
        }

        return Task.FromResult(run.ExitCode);
    }

    private sealed record ScriptedRun(int ExitCode, IReadOnlyList<ProcessOutputLine> Output, Exception? Failure);
}