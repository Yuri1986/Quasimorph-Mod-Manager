namespace QMM.Core.Logging.Abstractions;

/// <summary>
/// Deletes old log files.
/// </summary>
public interface ILogRetentionCleaner
{
    /// <summary>
    /// Deletes the QMM log files in <paramref name="folder" /> last written more than
    /// <paramref name="retentionDays" /> ago, except those of the run started at <paramref name="runStart" />.
    /// Files that don't match the log file pattern are never touched. Never throws for I/O problems.
    /// </summary>
    /// <returns>The number of files deleted.</returns>
    int Clean(string folder, DateTimeOffset runStart, int retentionDays);
}