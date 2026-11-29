namespace QMM.Core.Logging.Models;

/// <summary>
/// Where this run's log file goes, compared with the Log folder setting.
/// </summary>
public enum LogTargetStatus
{
    /// <summary>
    /// The Log folder setting is used.
    /// </summary>
    Configured,

    /// <summary>
    /// The Log folder setting couldn't be used, so the log goes to <c>&lt;AppData&gt;/logs</c>.
    /// </summary>
    Fallback,

    /// <summary>
    /// Neither folder could be used, so this run has no log file.
    /// </summary>
    None,
}