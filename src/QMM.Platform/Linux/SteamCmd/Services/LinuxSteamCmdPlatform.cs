using QMM.Core.SteamCmd.Abstractions;

namespace QMM.Platform.Linux.SteamCmd.Services;

/// <summary>
/// SteamCMD on Linux.
/// </summary>
public sealed class LinuxSteamCmdPlatform : ISteamCmdPlatform
{
    /// <inheritdoc />
    public string ExecutableName => "steamcmd.sh";

    /// <inheritdoc />
    public Uri ArchiveUri { get; } = new("https://steamcdn-a.akamaihd.net/client/installer/steamcmd_linux.tar.gz");

    /// <inheritdoc />
    public string? MissingLibraryHint =>
        "SteamCMD needs 32-bit libraries. Install lib32gcc-s1 on Debian or Ubuntu, or glibc.i686 and libstdc++.i686 on Fedora, then try again.";
}