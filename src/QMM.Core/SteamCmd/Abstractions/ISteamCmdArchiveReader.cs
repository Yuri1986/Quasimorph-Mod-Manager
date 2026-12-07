using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Opens a downloaded SteamCMD archive (<c>.zip</c>, <c>.tar.gz</c> or <c>.tgz</c>) and yields its entries in order.
/// Damage, while moving to the next entry or while reading an entry's content, surfaces as
/// <see cref="SteamCmdArchiveException" /> ("The SteamCMD archive is damaged: ...").
/// </summary>
public interface ISteamCmdArchiveReader
{
    /// <summary>
    /// Yields the entries of <paramref name="archivePath" />. Throws <see cref="SteamCmdArchiveException" /> on the
    /// first step when the file name isn't a supported archive.
    /// </summary>
    IAsyncEnumerable<SteamCmdArchiveEntry> ReadAsync(string archivePath, CancellationToken cancellationToken);
}