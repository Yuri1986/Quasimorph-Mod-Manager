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

    /// <inheritdoc />
    public event EventHandler? Finished;

    /// <summary>
    /// Raises <see cref="Finished" />, as a wizard closed through Finish does.
    /// </summary>
    public void Finish() => Finished?.Invoke(this, EventArgs.Empty);

    /// <inheritdoc />
    public Task OpenAsync()
    {
        OpenCount++;
        return Task.CompletedTask;
    }
}