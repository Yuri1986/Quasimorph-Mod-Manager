namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// What a SteamCMD run is doing, in the order a run goes through the stages.
/// </summary>
public enum SteamCmdStage
{
    /// <summary>
    /// SteamCMD has been started and hasn't said more yet.
    /// </summary>
    Starting,

    /// <summary>
    /// SteamCMD is checking for or installing an update of itself (its <c>[ 45%]</c> lines, printed in the system
    /// language).
    /// </summary>
    Updating,

    /// <summary>
    /// SteamCMD is logging in to Steam anonymously.
    /// </summary>
    Connecting,

    /// <summary>
    /// SteamCMD is downloading a Workshop item.
    /// </summary>
    Downloading,
}