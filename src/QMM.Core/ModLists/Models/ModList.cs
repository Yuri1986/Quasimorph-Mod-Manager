namespace QMM.Core.ModLists.Models;

/// <summary>
/// A named mod list: the active mods in load order.
/// </summary>
/// <param name="Name">The list's name, unique among the lists (ignoring case).</param>
/// <param name="Mods">The active mods, first loaded first.</param>
public sealed record ModList(string Name, IReadOnlyList<ModListEntry> Mods);