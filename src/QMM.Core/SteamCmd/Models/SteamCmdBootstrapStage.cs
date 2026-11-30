namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// The steps of installing SteamCMD, in order.
/// </summary>
public enum SteamCmdBootstrapStage
{
    /// <summary>
    /// Downloading Valve's archive.
    /// </summary>
    Downloading,

    /// <summary>
    /// Reading the downloaded archive through, before anything is extracted.
    /// </summary>
    Verifying,

    /// <summary>
    /// Unpacking the archive into the SteamCMD folder.
    /// </summary>
    Extracting,

    /// <summary>
    /// Running <c>steamcmd +quit</c> once so SteamCMD updates itself.
    /// </summary>
    Updating,
}