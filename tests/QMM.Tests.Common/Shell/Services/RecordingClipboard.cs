using QMM.App.Shell.Abstractions;

namespace QMM.Tests.Common.Shell.Services;

/// <summary>
/// <see cref="IClipboardService" /> that records the text it was given, or reports no clipboard.
/// </summary>
public sealed class RecordingClipboard : IClipboardService
{
    /// <summary>
    /// Whether a clipboard is available. When <see langword="false" />, nothing is recorded.
    /// </summary>
    public bool IsAvailable { get; set; } = true;

    /// <summary>
    /// The last text set, or <see langword="null" />.
    /// </summary>
    public string? Text { get; private set; }

    /// <inheritdoc />
    public Task<bool> SetTextAsync(string text)
    {
        if (IsAvailable)
        {
            Text = text;
        }

        return Task.FromResult(IsAvailable);
    }
}