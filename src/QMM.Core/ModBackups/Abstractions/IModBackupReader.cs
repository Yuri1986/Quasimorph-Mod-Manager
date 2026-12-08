using QMM.Core.Import.Models;
using QMM.Core.ModBackups.Models;

namespace QMM.Core.ModBackups.Abstractions;

/// <summary>
/// Finds the QMM metadata of a mod backup in an import's staging folder and turns it into the source the mod is
/// restored with.
/// </summary>
public interface IModBackupReader
{
    /// <summary>
    /// Reads <c>qmm-backup.json</c> from <paramref name="stagingFolder" />, or from its only subfolder when it holds
    /// nothing else (an unpacked backup imported with "Add folder"), and matches it to the found mod with the same
    /// <c>UniqueModName</c>.
    /// </summary>
    /// <param name="stagingFolder">The import's staging folder.</param>
    /// <param name="roots">The mods found in it.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The mod to restore with its recorded source; <see langword="null" /> when there is no metadata file,
    /// or it is unreadable, another format, a newer version, incomplete or names no found mod (the import then works
    /// like any archive, and the reason is logged).</returns>
    Task<RestoredMod?> ReadAsync(
        string stagingFolder,
        IReadOnlyList<FoundModRoot> roots,
        CancellationToken cancellationToken = default);
}