using QMM.Core.SteamCmd.Exceptions;

namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Checks a downloaded SteamCMD archive before anything is extracted, so a damaged download can't overwrite a working
/// SteamCMD.
/// </summary>
public interface ISteamCmdArchiveVerifier
{
    /// <summary>
    /// Reads <paramref name="archivePath" /> (a <c>.zip</c> or <c>.tar.gz</c>) to the end and checks that it holds
    /// <paramref name="executableName" /> at its top level.
    /// </summary>
    /// <exception cref="SteamCmdArchiveException">
    /// The archive has an unknown format, is damaged or cut short, or lacks the executable.
    /// </exception>
    Task VerifyAsync(string archivePath, string executableName, CancellationToken cancellationToken);
}