using QMM.Core.Library.Models;

namespace QMM.Core.Library.Abstractions;

/// <summary>
/// Finds the problems the library shows as warnings on the mods' rows and in the details panel.
/// </summary>
public interface IModProblemDetector
{
    /// <summary>
    /// Returns the problems among <paramref name="mods" />: missing or invalid manifests, duplicate
    /// <c>UniqueModName</c> values, missing dependencies, and (when <paramref name="loadOrder" /> is known) mods that
    /// load before a dependency. Without a load order every mod counts as enabled. Names compare case-sensitively,
    /// as the game does.
    /// </summary>
    IReadOnlyList<ModProblem> Detect(IReadOnlyList<InstalledMod> mods, ModLoadOrder? loadOrder);
}