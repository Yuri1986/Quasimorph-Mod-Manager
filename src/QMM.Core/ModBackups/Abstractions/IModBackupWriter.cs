using QMM.Core.Library.Models;
using QMM.Core.ModBackups.Exceptions;

namespace QMM.Core.ModBackups.Abstractions;

/// <summary>
/// Writes a mod backup: a zip that holds the mod's folder under its own name and <c>qmm-backup.json</c> at its root.
/// </summary>
public interface IModBackupWriter
{
    /// <summary>
    /// Writes the backup of <paramref name="mod" /> to <paramref name="path" />, replacing a file of that name only once
    /// the new one is complete. Links inside the folder are skipped. The work runs on the thread pool.
    /// </summary>
    /// <exception cref="ModBackupException">The mod has no valid manifest, a file or folder name in it couldn't be
    /// restored (it contains <c>:</c> or <c>\</c>; the message names it), or the folder or the file couldn't be read
    /// or written. No file is left at <paramref name="path" /> that wasn't there before.</exception>
    Task WriteAsync(InstalledMod mod, string path, CancellationToken cancellationToken = default);
}