using QMM.Core.Installation.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModBackups.Models;

namespace QMM.Core.Import.Models;

/// <summary>
/// An archive or folder put into staging, with the mods found in it.
/// </summary>
/// <param name="Name">The archive's file name or the folder's name, for messages.</param>
/// <param name="StagingFolder">The staging folder holding the contents; delete it when done.</param>
/// <param name="Roots">The mods found, at least one.</param>
/// <param name="Source">The source recorded in state for every mod installed from it, unless it is
/// <paramref name="Restored" />.</param>
/// <param name="Restored">The mod of a QMM backup that is installed with its recorded source; <see langword="null" />
/// for any other archive or folder.</param>
public sealed record ImportPackage(
    string Name,
    string StagingFolder,
    IReadOnlyList<FoundModRoot> Roots,
    ArchiveModSource Source,
    RestoredMod? Restored = null)
{
    /// <summary>
    /// What the installer gets for <paramref name="root" />: the restored mod's own source, else the archive source.
    /// </summary>
    public IModSource SourceFor(FoundModRoot root)
    {
        ArgumentNullException.ThrowIfNull(root);
        return Restored is { } restored && restored.Root == root
            ? restored.Source
            : new ImportedModSource(root.Path, Source);
    }
}