namespace QMM.App.Shell.Models;

/// <summary>
/// Which entries the log drawer shows.
/// </summary>
public enum LogFilter
{
    /// <summary>
    /// Every entry.
    /// </summary>
    All,

    /// <summary>
    /// Information and more detailed entries.
    /// </summary>
    Info,

    /// <summary>
    /// Warnings.
    /// </summary>
    Warnings,

    /// <summary>
    /// Errors and crashes.
    /// </summary>
    Errors,
}