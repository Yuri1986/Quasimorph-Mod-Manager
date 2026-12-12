using QMM.App.Setup.Abstractions;

namespace QMM.Tests.Common.Setup.Services;

/// <summary>
/// <see cref="IFirstRunWizardOpener" /> that counts how often the wizard was opened.
/// </summary>
public sealed class RecordingWizardOpener : IFirstRunWizardOpener
{
    /// <summary>
    /// How often <see cref="OpenAsync" /> was called.
    /// </summary>
    public int OpenCount { get; private set; }

    /// <summary>
    /// Runs when <see cref="OpenAsync" /> is called, for tests that check what had happened before the wizard opened.
    /// </summary>
    public Action? Opening { get; set; }

    /// <summary>
    /// The token of the last <see cref="OpenAsync" /> call.
    /// </summary>
    public CancellationToken LastToken { get; private set; }

    /// <inheritdoc />
    public Task OpenAsync(CancellationToken cancellationToken = default)
    {
        OpenCount++;
        LastToken = cancellationToken;
        Opening?.Invoke();
        return Task.CompletedTask;
    }
}