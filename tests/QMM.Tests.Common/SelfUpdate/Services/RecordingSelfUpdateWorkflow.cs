using QMM.App.SelfUpdate.Abstractions;

namespace QMM.Tests.Common.SelfUpdate.Services;

/// <summary>
/// An <see cref="ISelfUpdateWorkflow" /> that counts the menu checks.
/// </summary>
public sealed class RecordingSelfUpdateWorkflow : ISelfUpdateWorkflow
{
    /// <summary>
    /// How often Help → Check for QMM updates ran.
    /// </summary>
    public int Checks { get; private set; }

    /// <inheritdoc />
    public Task CheckAsync(CancellationToken cancellationToken = default)
    {
        Checks++;
        return Task.CompletedTask;
    }
}