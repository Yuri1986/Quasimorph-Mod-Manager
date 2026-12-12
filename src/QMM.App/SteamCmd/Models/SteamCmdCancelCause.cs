namespace QMM.App.SteamCmd.Models;

/// <summary>
/// Who stopped a SteamCMD download or check in a settings form; the first request counts.
/// </summary>
public enum SteamCmdCancelCause
{
    /// <summary>
    /// The user clicked Cancel.
    /// </summary>
    User,

    /// <summary>
    /// The Settings window or the wizard was closed.
    /// </summary>
    WindowClosed,
}