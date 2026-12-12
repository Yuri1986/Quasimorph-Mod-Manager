namespace QMM.Core.Library.Models;

/// <summary>
/// The library as one scan found it: the mods, the game's load order and the problems among them.
/// </summary>
/// <param name="Mods">One entry per folder in the mods folder, sorted by folder name.</param>
/// <param name="LoadOrder">The game's load order, or <see langword="null" /> when it can't be read (for example when the game data folder isn't set).</param>
/// <param name="Problems">The problems among the mods, shown as warnings on their rows and in the details panel.</param>
public sealed record LibrarySnapshot(
    IReadOnlyList<InstalledMod> Mods,
    ModLoadOrder? LoadOrder,
    IReadOnlyList<ModProblem> Problems)
{
    /// <summary>
    /// The snapshot of an empty or missing mods folder.
    /// </summary>
    public static readonly LibrarySnapshot Empty = new([], null, []);
}