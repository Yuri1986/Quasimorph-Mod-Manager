using QMM.Core.Library.Models;

namespace QMM.Core.Installation.Abstractions;

/// <summary>
/// Finds the dependencies of a mod being installed that nothing in the mods folder provides (install step 8).
/// </summary>
public interface IModDependencyChecker
{
    /// <summary>
    /// Returns the manifest's dependencies, each once and in manifest order, that neither the mod itself nor an
    /// installed mod provides. Mods in <paramref name="replacedFolders" /> don't count (they went to the trash);
    /// folder names are compared the way the OS compares paths.
    /// </summary>
    IReadOnlyList<string> FindMissing(
        ModManifest manifest,
        IReadOnlyList<InstalledMod> installedMods,
        IReadOnlyList<string> replacedFolders);
}