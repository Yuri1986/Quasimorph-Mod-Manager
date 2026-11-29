namespace QMM.Core.Library.Models;

/// <summary>
/// The kinds of problem the Problems panel shows (Player.log load failures come later, from F15).
/// </summary>
public enum ModProblemKind
{
    /// <summary>
    /// A folder has no <c>modmanifest.json</c>.
    /// </summary>
    MissingManifest,

    /// <summary>
    /// A folder's <c>modmanifest.json</c> can't be used.
    /// </summary>
    InvalidManifest,

    /// <summary>
    /// Two or more folders have the same <c>UniqueModName</c>.
    /// </summary>
    DuplicateUniqueModName,

    /// <summary>
    /// An enabled mod depends on a <c>UniqueModName</c> that no enabled mod provides.
    /// </summary>
    MissingDependency,

    /// <summary>
    /// An enabled mod comes before one of its dependencies in the load order.
    /// </summary>
    LoadsBeforeDependency,
}