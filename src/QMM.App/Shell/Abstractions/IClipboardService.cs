namespace QMM.App.Shell.Abstractions;

/// <summary>
/// The system clipboard.
/// </summary>
public interface IClipboardService
{
    /// <summary>
    /// Puts <paramref name="text" /> on the clipboard. Returns whether a clipboard was available.
    /// </summary>
    Task<bool> SetTextAsync(string text);
}