using QMM.Core.Library.Models;
using QMM.Core.ModLists.Models;

namespace QMM.Core.ModLists.Abstractions;

/// <summary>
/// Builds mod lists from the library and compares them with it.
/// </summary>
public interface IModListComposer
{
    /// <summary>
    /// The list <paramref name="name" /> of <paramref name="activeNames" /> in that order, with each mod's title and
    /// download source taken from <paramref name="mods" /> (the first copy of a duplicate wins).
    /// </summary>
    ModList Compose(string name, IReadOnlyList<string> activeNames, IReadOnlyList<InstalledMod> mods);

    /// <summary>
    /// <paramref name="list" /> with the entries of <paramref name="previous" /> named in <paramref name="missing" />
    /// (mods that aren't installed) put back at their places in <paramref name="previous" />: each after the entry it
    /// followed there, the entries of <paramref name="list" /> keeping their order.
    /// </summary>
    ModList KeepMissing(ModList list, ModList previous, IReadOnlyCollection<string> missing);

    /// <summary>
    /// <paramref name="list" /> without the entries named in <paramref name="uniqueModNames" />, the others keeping
    /// their order.
    /// </summary>
    ModList Without(ModList list, IReadOnlyCollection<string> uniqueModNames);

    /// <summary>
    /// The entries of <paramref name="list" /> whose UniqueModName none of <paramref name="mods" /> has.
    /// </summary>
    IReadOnlyList<ModListEntry> Missing(ModList list, IReadOnlyList<InstalledMod> mods);

    /// <summary>
    /// <paramref name="name" /> trimmed, or with " (2)", " (3)", ... appended when a list in
    /// <paramref name="existing" /> already has it (ignoring case).
    /// </summary>
    string UniqueName(string name, IReadOnlyList<ModList> existing);
}