using QMM.App.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.Tests.Common.Queue.Services;

/// <summary>
/// An <see cref="IDownloadQueueWorkflow" /> that records its calls, reports <see cref="ProgressSteps" /> and answers
/// <see cref="Result" />.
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

    /// <inheritdoc />
    public Task<QueueRunResult?> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        RunCalls++;
        foreach (var step in ProgressSteps)
        {
            progress?.Report(step);
        }

        return Task.FromResult(Result);
    }
}