using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;

namespace QMM.Core.Installation.Abstractions;

/// <summary>
/// Chooses the folder under <c>mods/</c> that a mod installs into (install path step 3).
/// </summary>
public interface ITargetFolderSelector
{
    /// <summary>
    /// Picks, in this order: the folder recorded in <paramref name="state" /> for the same mod; an untracked folder
    /// the source recognizes by name; for sources that adopt by name, an untracked manual folder with the same
    /// <c>UniqueModName</c>; otherwise the source's new folder name. A new name that is taken by a different mod is
    /// numbered by the source (<see cref="IModSource.GetNumberedFolderName" />), from 2 up.
    /// </summary>
    /// <param name="source">The mod being installed.</param>
    /// <param name="manifest">Its manifest.</param>
    /// <param name="mods">The folders in the mods folder, as scanned.</param>
    /// <param name="state">QMM's state entries, keyed by folder.</param>
    /// <returns>The folder's name (not a path) and why it was chosen.</returns>
    TargetFolder Select(
        IModSource source,
        ModManifest manifest,
        IReadOnlyList<InstalledMod> mods,
        IReadOnlyDictionary<string, ModStateEntry> state);
}