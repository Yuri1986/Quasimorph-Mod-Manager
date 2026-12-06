using QMM.App.SelfRemoval.Abstractions;

namespace QMM.Tests.Common.SelfRemoval.Services;

/// <summary>
/// An <see cref="IQmmRemovalWorkflow" /> that counts the runs of More → Remove QMM from this computer.
/// </summary>
public sealed class RecordingQmmRemovalWorkflow : IQmmRemovalWorkflow
{
    /// <summary>
    /// How often the removal ran.
    /// </summary>
    public int Runs { get; private set; }

    /// <inheritdoc />
    public Task RunAsync()
    {
        Runs++;
        return Task.CompletedTask;
    }
}