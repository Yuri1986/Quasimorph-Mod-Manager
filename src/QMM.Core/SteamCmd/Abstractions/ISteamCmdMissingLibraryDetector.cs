namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Recognises the output of a SteamCMD that can't start because system libraries are missing.
/// </summary>
public interface ISteamCmdMissingLibraryDetector
{
    /// <summary>
    /// Whether <paramref name="line" /> says that a library (or the 32-bit loader) is missing.
    /// </summary>
    bool IsMissingLibrary(string line);
}