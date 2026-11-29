using QMM.Core.SteamCmd.Abstractions;

namespace QMM.Platform.MacOS.SteamCmd.Services;

/// <summary>
/// SteamCMD on macOS.
/// </summary>
public sealed class MacOSSteamCmdPlatform : ISteamCmdPlatform
{
    /// <inheritdoc />
    public string ExecutableName => "steamcmd.sh";

    /// <inheritdoc />
    public Uri ArchiveUri { get; } = new("https://steamcdn-a.akamaihd.net/client/installer/steamcmd_osx.tar.gz");

    /// <inheritdoc />
    public string? MissingLibraryHint => null;
}