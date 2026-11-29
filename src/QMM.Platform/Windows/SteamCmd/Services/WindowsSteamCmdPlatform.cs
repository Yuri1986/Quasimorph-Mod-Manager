using QMM.Core.SteamCmd.Abstractions;

namespace QMM.Platform.Windows.SteamCmd.Services;

/// <summary>
/// SteamCMD on Windows.
/// </summary>
public sealed class WindowsSteamCmdPlatform : ISteamCmdPlatform
{
    /// <inheritdoc />
    public string ExecutableName => "steamcmd.exe";

    /// <inheritdoc />
    public Uri ArchiveUri { get; } = new("https://steamcdn-a.akamaihd.net/client/installer/steamcmd.zip");

    /// <inheritdoc />
    public string? MissingLibraryHint => null;
}