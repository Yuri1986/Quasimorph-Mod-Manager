namespace QMM.App.Shell.Abstractions;

/// <summary>
/// Opens a log file in the app the OS uses for it and says why when that fails, logging it once as a warning.
/// </summary>
public interface ILogFileOpener
{
    /// <summary>
    /// Opens the log file <paramref name="path" /> without showing anything, for callers that show the failure
    /// themselves.
    /// </summary>
    /// <returns><see langword="null" /> when the file opened, otherwise why it didn't.</returns>
    Task<string?> TryOpenAsync(string path);
}