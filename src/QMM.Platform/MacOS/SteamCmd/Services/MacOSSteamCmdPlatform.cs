using QMM.Core.SteamCmd.Abstractions;

namespace QMM.Platform.MacOS.SteamCmd.Services;

/// <summary>
/// SteamCMD on MacOS.
/// </summary>
public sealed class MacOSSteamCmdPlatform : ISteamCmdPlatform
{
    /// <inheritdoc />
    public string ExecutableName => "steamcmd.sh";
}