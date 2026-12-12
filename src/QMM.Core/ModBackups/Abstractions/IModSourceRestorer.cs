using QMM.Core.Import.Models;
using QMM.Core.Installation.Abstractions;
using QMM.Core.ModBackups.Models;

namespace QMM.Core.ModBackups.Abstractions;

/// <summary>
/// Restores the source of a backed-up mod of one source kind (spec "Mod backups"), so the mod comes back with it.
/// <see cref="IModBackupReader" /> asks the one that <see cref="Handles" /> the recorded source; a mod no kind handles
/// is imported like any archive.
/// </summary>
public interface IModSourceRestorer
{
    /// <summary>
    /// Whether <paramref name="entry" /> records a source of this kind.
    /// </summary>
    bool Handles(ModBackupEntry entry);

    /// <summary>
    /// The source that installs the backed-up mod from <paramref name="root" /> with what <paramref name="entry" />
    /// records, or <see langword="null" /> (logged) when the recorded source can't be trusted: the backup is then
    /// imported like any archive.
    /// </summary>
    IModSource? Restore(FoundModRoot root, ModBackupEntry entry);
}