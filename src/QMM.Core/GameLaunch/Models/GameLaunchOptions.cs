namespace QMM.Core.GameLaunch.Models;

/// <summary>
/// Timing of the game launcher.
/// </summary>
/// <param name="EarlyExitWait">
/// How long to watch the started process for an immediate failure. A process still running after this time counts as
/// started and is left alone; one that exits with code 0 in this time (a launcher handing over) counts as started too.
/// </param>
public sealed record GameLaunchOptions(TimeSpan EarlyExitWait)
{
    /// <summary>
    /// The default: watch for 3 seconds.
    /// </summary>
    public static readonly GameLaunchOptions Default = new(TimeSpan.FromSeconds(3));
}