using QMM.Core.GitHub.Models;
using QMM.Core.Import.Models;
using QMM.Core.Library.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// Decides which mods of a release's package install, and into which folders, for a first install and for an update
/// group (spec "From GitHub" and "Mod updates").
/// </summary>
public interface IGitHubInstallPlanner
{
    /// <summary>
    /// A first install of the mods the user picked; a release that holds one mod may reuse a folder that state records
    /// for the repository.
    /// </summary>
    /// <param name="selected">The picked mods of the package.</param>
    /// <param name="recorded">The source to record for each of them.</param>
    /// <param name="isOnlyModOfRelease">Whether the package holds just one mod.</param>
    IReadOnlyList<GitHubPlannedMod> PlanFirstInstall(
        IReadOnlyList<FoundModRoot> selected,
        GitHubModSource recorded,
        bool isOnlyModOfRelease);

    /// <summary>
    /// An update of one mod from a release that holds one mod: it goes into that mod's own folder whatever the root's
    /// <c>UniqueModName</c> (a renamed mod keeps updating in place), never into another folder of the repository.
    /// </summary>
    GitHubPlannedMod PlanOnlyMod(InstalledMod mod, FoundModRoot root, GitHubModSource recorded);

    /// <summary>
    /// An update of several mods of a group, or of one mod from a mod pack: the package's mods that match a mod of
    /// the group by <c>UniqueModName</c>. Each goes into its own recorded folder and keeps its own source, with the
    /// asset pattern, tag and date of <paramref name="recorded" />. A second installed copy of a mod is attached to
    /// the first copy's plan; a mod with an unreadable manifest, or one the release no longer contains, is an error.
    /// </summary>
    GitHubUpdatePlan PlanGroup(IReadOnlyList<InstalledMod> mods, ImportPackage package, GitHubModSource recorded);
}