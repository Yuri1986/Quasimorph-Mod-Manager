using QMM.Core.SteamCmd.Abstractions;

namespace QMM.Platform.Windows.SteamCmd.Services;

/// <summary>
/// SteamCMD on Windows.
/// </summary>
public sealed class WindowsSteamCmdPlatform : ISteamCmdPlatform
{
    /// <inheritdoc />
    public string ExecutableName => "steamcmd.exe";
}