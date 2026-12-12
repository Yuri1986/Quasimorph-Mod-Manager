using QMM.App.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.Tests.Common.Queue.Services;

/// <summary>
/// An <see cref="IDownloadQueueWorkflow" /> that records its calls, reports <see cref="ProgressSteps" /> and answers
/// <see cref="Result" />. With <see cref="Hold" /> set, a run waits until it is completed or the run's token is cancelled
/// (then it throws <see cref="OperationCanceledException" />, as the real workflow does after its summary).
/// </summary>
public sealed class ScriptedDownloadQueueWorkflow : IDownloadQueueWorkflow
{
    /// <summary>
    /// How many times <see cref="RunAsync" /> ran.
    /// </summary>
    public int RunCalls { get; private set; }

    /// <summary>
    /// The result of every run; <see langword="null" /> as if the guard refused. Defaults to an empty run.
    /// </summary>
    public QueueRunResult? Result { get; set; } = QueueRunResult.Empty;

    /// <summary>
    /// The steps reported to the progress, in order.
    /// </summary>
    public IReadOnlyList<string> ProgressSteps { get; set; } = [];

    /// <summary>
    /// The token every run received, in order.
    /// </summary>
    public List<CancellationToken> Tokens { get; } = [];

    /// <summary>
    /// When set, the next runs wait for it before they answer; a cancelled token ends the wait with
    /// <see cref="OperationCanceledException" />.
    /// </summary>
    public TaskCompletionSource? Hold { get; set; }

    /// <summary>
    /// When set, every run throws it (after <see cref="Hold" />).
    /// </summary>
    public Exception? Failure { get; set; }

    /// <inheritdoc />
    public async Task<QueueRunResult?> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        RunCalls++;
        Tokens.Add(cancellationToken);
        foreach (var step in ProgressSteps)
        {
            progress?.Report(step);
        }

        if (Hold is { } hold)
        {
            await hold.Task.WaitAsync(cancellationToken);
        }

        return Failure is { } failure ? throw failure : Result;
    }
}