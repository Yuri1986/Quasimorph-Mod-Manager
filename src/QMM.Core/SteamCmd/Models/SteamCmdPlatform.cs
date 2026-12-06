namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// What SteamCMD looks like on the running OS. QMM.Platform registers the running OS's value as an instance.
/// </summary>
/// <param name="ExecutableName">
/// The file in the SteamCMD folder that is run: <c>steamcmd.exe</c> on Windows, <c>steamcmd.sh</c> elsewhere.
/// </param>
/// <param name="ArchiveUri">Valve's SteamCMD archive for this OS: a <c>.zip</c> on Windows, a <c>.tar.gz</c> elsewhere.</param>
/// <param name="MissingLibraryHint">
/// What to tell the user when SteamCMD can't start because system libraries are missing (the 32-bit libraries on
/// Linux), or <see langword="null" /> when the OS has no such hint.
/// </param>
public sealed record SteamCmdPlatform(string ExecutableName, Uri ArchiveUri, string? MissingLibraryHint);