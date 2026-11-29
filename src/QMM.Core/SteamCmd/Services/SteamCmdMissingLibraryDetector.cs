using QMM.Core.SteamCmd.Abstractions;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdMissingLibraryDetector" /> on the dynamic loader's message for a missing shared library, and
/// on the shell's "No such file or directory" for SteamCMD's 32-bit binary, which is what a missing 32-bit loader
/// looks like on a 64-bit Linux.
/// </summary>
public sealed class SteamCmdMissingLibraryDetector : ISteamCmdMissingLibraryDetector
{
    /// <inheritdoc />
    public bool IsMissingLibrary(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        return line.Contains("error while loading shared libraries", StringComparison.OrdinalIgnoreCase)
            || (line.Contains("linux32/steamcmd", StringComparison.Ordinal)
                && line.Contains("No such file or directory", StringComparison.OrdinalIgnoreCase));
    }
}