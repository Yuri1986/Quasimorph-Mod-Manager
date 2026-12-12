using QMM.App.Setup.Abstractions;

namespace QMM.Tests.Common.Setup.Services;

/// <summary>
/// <see cref="IFirstRunWizardFollowUp" /> that counts how often it ran.
/// </summary>
public sealed class RecordingWizardFollowUp : IFirstRunWizardFollowUp
{
    /// <summary>
    /// How often <see cref="RunAsync" /> was called.
    /// </summary>
    public int RunCount { get; private set; }

    /// <summary>
    /// The token of the last <see cref="RunAsync" /> call.
    /// </summary>
    public CancellationToken LastToken { get; private set; }

    /// <inheritdoc />
    public Task RunAsync(CancellationToken cancellationToken = default)
    {
        RunCount++;
        LastToken = cancellationToken;
        return Task.CompletedTask;
    }
}