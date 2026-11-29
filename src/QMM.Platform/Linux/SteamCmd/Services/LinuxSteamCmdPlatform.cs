using QMM.Core.SteamCmd.Abstractions;

namespace QMM.Platform.Linux.SteamCmd.Services;

/// <summary>
/// SteamCMD on Linux.
/// </summary>
public sealed class LinuxSteamCmdPlatform : ISteamCmdPlatform
{
    /// <inheritdoc />
    public string ExecutableName => "steamcmd.sh";
}