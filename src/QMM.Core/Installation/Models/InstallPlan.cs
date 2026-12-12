using QMM.Core.Library.Models;

namespace QMM.Core.Installation.Models;

/// <summary>
/// What an install is about to do, read and decided before anything changes.
/// </summary>
/// <param name="ModsFolder">The game's mods folder, which exists.</param>
/// <param name="Root">The staged mod's root folder and its manifest.</param>
/// <param name="Title">The source's title, or the manifest's <c>UniqueModName</c> when the source has none.</param>
/// <param name="Target">The folder the mod installs into, and why.</param>
/// <param name="Mods">The mods installed now.</param>
/// <param name="DuplicateMods">The other installed folders with the same <c>UniqueModName</c>.</param>
public sealed record InstallPlan(
    string ModsFolder,
    ModRoot Root,
    string Title,
    TargetFolder Target,
    IReadOnlyList<InstalledMod> Mods,
    IReadOnlyList<InstalledMod> DuplicateMods);