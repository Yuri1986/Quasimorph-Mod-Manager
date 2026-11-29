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

    /// <summary>
    /// Valve's SteamCMD archive for this OS: a <c>.zip</c> on Windows, a <c>.tar.gz</c> elsewhere.
    /// </summary>
    Uri ArchiveUri { get; }

    /// <summary>
    /// What to tell the user when SteamCMD can't start because system libraries are missing (the 32-bit libraries
    /// on Linux), or <see langword="null" /> when the OS has no such hint.
    /// </summary>
    string? MissingLibraryHint { get; }
}