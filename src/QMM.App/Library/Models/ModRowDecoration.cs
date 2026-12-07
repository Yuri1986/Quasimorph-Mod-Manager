using QMM.Core.Library.Models;
using QMM.Core.LoadFailures.Models;

namespace QMM.App.Library.Models;

/// <summary>
/// What a library row's status, load position, warnings and problems depend on.
/// </summary>
/// <param name="Staged">The staged load order, or <see langword="null" /> while it isn't known.</param>
/// <param name="ActiveNames">The staged Active list's UniqueModNames, in load order.</param>
/// <param name="InstalledMods">The mods of the last scan, in scan order.</param>
/// <param name="ScanProblems">The last scan's problems, shown while the load order isn't known.</param>
/// <param name="LoadFailures">The load failures of the last game start, if Player.log was read.</param>
public sealed record ModRowDecoration(
    ModLoadOrder? Staged,
    IReadOnlyList<string> ActiveNames,
    IReadOnlyList<InstalledMod> InstalledMods,
    IReadOnlyList<ModProblem> ScanProblems,
    PlayerLogReport? LoadFailures);