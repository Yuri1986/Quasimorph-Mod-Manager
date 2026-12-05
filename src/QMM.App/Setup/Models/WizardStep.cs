namespace QMM.App.Setup.Models;

/// <summary>
/// The steps of the first-run wizard, in order.
/// </summary>
public enum WizardStep
{
    /// <summary>What QMM does and what setup will ask.</summary>
    Welcome,

    /// <summary>Game folder, mods folder and game data folder.</summary>
    Game,

    /// <summary>Download SteamCMD into the SteamCMD folder.</summary>
    SteamCmd,

    /// <summary>Theme and accent colour, previewed at once.</summary>
    Look,

    /// <summary>A summary of the values with Fix links, and Finish.</summary>
    Ready,
}