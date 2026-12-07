namespace QMM.Core.GitHub.Models;

/// <summary>
/// What an update of several mods from one package installs.
/// </summary>
/// <param name="Mods">The mods to install, one per <c>UniqueModName</c>.</param>
/// <param name="Errors">Why a mod of the group can't be updated, after "&lt;title&gt;: ", in group order.</param>
/// <param name="LeftOut">The labels of the package's mods that no mod of the group matches.</param>
public sealed record GitHubUpdatePlan(
    IReadOnlyList<GitHubPlannedMod> Mods,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> LeftOut);