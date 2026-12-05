using QMM.App.Settings.Abstractions;

namespace QMM.Tests.Common.Settings.Services;

/// <summary>
/// <see cref="ISettingsWindowOpener" /> that opens nothing and counts the calls.
/// </summary>
public sealed class RecordingSettingsWindowOpener : ISettingsWindowOpener
{
    /// <summary>
    /// How often the Settings window was opened.
    /// </summary>
    public int OpenCount { get; private set; }

    /// <inheritdoc />
    public event EventHandler? Closed;

    /// <summary>
    /// Raises <see cref="Closed" />, as closing the real window does.
    /// </summary>
    public void Close() => Closed?.Invoke(this, EventArgs.Empty);

    /// <inheritdoc />
    public Task OpenAsync()
    {
        OpenCount++;
        return Task.CompletedTask;
    }
}