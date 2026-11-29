namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// What SteamCMD looks like on the running OS. One implementation per OS in QMM.Platform.
/// </summary>
public interface ISteamCmdPlatform
{
    /// <summary>
    /// The file in the SteamCMD folder that is run: <c>steamcmd.exe</c> on Windows, <c>steamcmd.sh</c> elsewhere.
    /// </summary>
    string ExecutableName { get; }
}