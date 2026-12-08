using QMM.Core.Logging.Models;

namespace QMM.Core.Logging.Abstractions;

/// <summary>
/// This run's log file, fixed at startup: a changed folder or size limit applies from the next start.
/// </summary>
public interface ILogSession
{
    /// <summary>
    /// The UTC start time that names the log file.
    /// </summary>
    DateTimeOffset StartedAt { get; }

    /// <summary>
    /// The chosen folder, with the reason for a fallback (the status-bar note's text).
    /// </summary>
    LogTarget Target { get; }

    /// <summary>
    /// The first log file of this run, or <see langword="null" /> when the run has no log file. The log pane's Clear
    /// moves logging to a newer file (<see cref="ILogFileSwitcher" />).
    /// </summary>
    string? FilePath { get; }

    /// <summary>
    /// The size at which the file is continued in the next one.
    /// </summary>
    long FileSizeLimitBytes { get; }
}