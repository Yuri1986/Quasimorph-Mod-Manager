namespace QMM.Core.Logging.Abstractions;

/// <summary>
/// Writes out everything logged so far and closes the log file, for a process that is about to die.
/// </summary>
public interface ILogFlusher
{
    /// <summary>
    /// Flushes and closes the log. Entries logged afterwards are dropped.
    /// </summary>
    void FlushAndClose();
}