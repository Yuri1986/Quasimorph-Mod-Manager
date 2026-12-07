namespace QMM.App.Shell.Abstractions;

/// <summary>
/// The log drawer's Copy and Export to file: puts the log text on the clipboard or in a file the user picks, and says
/// in a dialog when that fails.
/// </summary>
public interface ILogExporter
{
    /// <summary>
    /// Copies <paramref name="text" /> to the clipboard, or says that no clipboard is available.
    /// </summary>
    Task CopyAsync(string text);

    /// <summary>
    /// Asks for a file (suggesting a dated text file) and writes the result of <paramref name="text" /> to it, plus a
    /// line break. <paramref name="text" /> is called only after the user picked the file, so the export holds the log
    /// as it is then. Does nothing when the user cancels; a failed write is shown in an error dialog.
    /// </summary>
    Task ExportAsync(Func<string> text);
}