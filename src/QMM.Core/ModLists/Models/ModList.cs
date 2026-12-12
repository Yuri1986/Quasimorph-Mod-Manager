namespace QMM.Core.ModLists.Models;

/// <summary>
/// A named mod list: the active mods in load order.
/// </summary>
/// <param name="Name">The list's name, unique among the lists (compared by <see cref="NameComparer" />).</param>
/// <param name="Mods">The active mods, first loaded first.</param>
public sealed record ModList(string Name, IReadOnlyList<ModListEntry> Mods)
{
    /// <summary>
    /// The one rule list names compare by: ordinal, ignoring case. A name that differs only in case names the same list.
    /// </summary>
    public static StringComparer NameComparer { get; } = StringComparer.OrdinalIgnoreCase;

    /// <summary>
    /// Whether this list is the one named <paramref name="name" /> (by <see cref="NameComparer" />).
    /// </summary>
    public bool IsNamed(string? name) => NameComparer.Equals(Name, name);
}