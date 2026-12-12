namespace QMM.Core.Installation.Models;

/// <summary>
/// Why a target folder was chosen (install path step 3).
/// </summary>
public enum TargetFolderReason
{
    /// <summary>
    /// QMM state records the same mod in this folder.
    /// </summary>
    Tracked,

    /// <summary>
    /// An untracked folder that the source recognizes by its name.
    /// </summary>
    AdoptedByFolderName,

    /// <summary>
    /// An untracked manual folder with the same <c>UniqueModName</c>.
    /// </summary>
    AdoptedByUniqueModName,

    /// <summary>
    /// A new folder.
    /// </summary>
    New,

    /// <summary>
    /// The folder the new folder's name gives already holds the same mod (by <c>UniqueModName</c>), untracked: the mod
    /// is reinstalled in place, keeping its user files.
    /// </summary>
    ReinstalledInPlace,
}