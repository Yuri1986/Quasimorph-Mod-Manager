namespace QMM.Core.Logging.Abstractions;

/// <summary>
/// Starts a new log file for the rest of the run, with the first entries every file holds. The old file stays in the
/// log folder and is deleted by retention like any other.
/// </summary>
public interface INewLogFileStarter
{
    /// <summary>
    /// Starts the new file. A failure is logged as a warning and logging continues in the old file.
    /// </summary>
    Task StartAsync();
}