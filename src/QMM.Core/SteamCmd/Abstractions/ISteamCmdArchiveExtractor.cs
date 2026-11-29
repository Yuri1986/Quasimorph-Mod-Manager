using QMM.Core.SteamCmd.Exceptions;

namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Unpacks the SteamCMD archive: a <c>.zip</c> or a <c>.tar.gz</c>, chosen by the file extension.
/// </summary>
public interface ISteamCmdArchiveExtractor
{
    /// <summary>
    /// Extracts <paramref name="archivePath" /> into <paramref name="destinationFolder" />, replacing files of the same
    /// name.
    /// </summary>
    /// <returns>The extracted files the archive marks as executable, as full paths.</returns>
    /// <exception cref="SteamCmdArchiveException">
    /// The archive has an unknown format, is damaged, or has an entry that would land outside the folder.
    /// </exception>
    Task<IReadOnlyList<string>> ExtractAsync(
        string archivePath,
        string destinationFolder,
        CancellationToken cancellationToken);
}