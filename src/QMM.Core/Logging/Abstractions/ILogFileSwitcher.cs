namespace QMM.Core.Logging.Abstractions;

/// <summary>
/// Moves this run's log file sink to a new file, leaving the old file behind (the log pane's Clear).
/// </summary>
public interface ILogFileSwitcher
{
    /// <summary>
    /// The file this run logs to now, or <see langword="null" /> when the run has no log file.
    /// </summary>
    string? CurrentFilePath { get; }

    /// <summary>
    /// Closes the current file and continues in a new one named by the current time. Does file I/O, so call it off
    /// the UI thread.
    /// </summary>
    /// <returns>The new file, or <see langword="null" /> when the run has no log file (nothing changes).</returns>
    string? SwitchToNewFile();
}