using QMM.Core.Library.Models;

namespace QMM.Core.GitHub.Models;

/// <summary>
/// One mod to install from a release's package.
/// </summary>
/// <param name="Label">The mod's <c>UniqueModName</c> (or path in the release), for progress and errors.</param>
/// <param name="Mod">Its source for the installer.</param>
/// <param name="Title">On an update, the title of the installed mod it updates; <see langword="null" /> on a first
/// install.</param>
/// <param name="OtherCopies">The other installed copies of that mod in the update group, which it doesn't
/// update.</param>
public sealed record GitHubPlannedMod(
    string Label,
    GitHubReleaseModSource Mod,
    string? Title,
    IReadOnlyList<InstalledMod> OtherCopies);