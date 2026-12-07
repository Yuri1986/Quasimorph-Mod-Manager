namespace QMM.Core.Logging.Models;

/// <summary>
/// The log feed's fixed limits, shared by the feed and the log pane.
/// </summary>
public static class LogFeedLimits
{
    /// <summary>
    /// How many recent entries the feed keeps.
    /// </summary>
    public const int Capacity = 1000;
}