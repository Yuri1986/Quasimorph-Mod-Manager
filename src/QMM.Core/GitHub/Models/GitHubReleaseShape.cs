namespace QMM.Core.GitHub.Models;

/// <summary>
/// How many mods a release's package holds, which decides whether a first install may reuse a folder that state
/// records for the repository.
/// </summary>
public enum GitHubReleaseShape
{
    /// <summary>
    /// The package holds just one mod: a first install reuses a tracked folder of the repository.
    /// </summary>
    SingleMod,

    /// <summary>
    /// The package holds several mods that share the repository: their folders are told apart by name.
    /// </summary>
    ModPack,
}