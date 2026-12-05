using QMM.Core.Library.Models;

namespace QMM.Core.LoadOrder.Abstractions;

/// <summary>
/// The edits of the main window's Inactive and Active lists, made on a staged copy of <c>modprefs.json</c>'s load order
/// that nothing writes until Save (spec "Enable, disable and load order"). A mod is active when the game loads it: it
/// isn't in <c>Disabled</c>. The Active list is the load order: the installed, not disabled mods in <c>Order</c>, by
/// position, then the installed, not disabled mods missing from <c>Order</c>.
/// </summary>
public interface ILoadOrderStaging
{
    /// <summary>
    /// The Active list: the UniqueModNames of <paramref name="installed" /> that <paramref name="loadOrder" /> loads, in
    /// load order. Each name appears once.
    /// </summary>
    IReadOnlyList<string> ActiveNames(ModLoadOrder loadOrder, IReadOnlyList<string> installed);

    /// <summary>
    /// Makes <paramref name="names" /> active and puts them at the end of the Active list, in the order given.
    /// </summary>
    ModLoadOrder Activate(ModLoadOrder loadOrder, IReadOnlyList<string> installed, IReadOnlyList<string> names);

    /// <summary>
    /// Makes <paramref name="names" /> inactive (adds them to <c>Disabled</c>); their <c>Order</c> entries stay.
    /// </summary>
    ModLoadOrder Deactivate(ModLoadOrder loadOrder, IReadOnlyList<string> names);

    /// <summary>
    /// Moves the active <paramref name="name" /> by <paramref name="offset" /> places in the Active list (-1 is up),
    /// stopping at either end. An inactive name changes nothing.
    /// </summary>
    ModLoadOrder Move(ModLoadOrder loadOrder, IReadOnlyList<string> installed, string name, int offset);

    /// <summary>
    /// Moves the active <paramref name="name" /> to the Active-list place of <paramref name="target" /> (drag and drop).
    /// </summary>
    ModLoadOrder MoveTo(ModLoadOrder loadOrder, IReadOnlyList<string> installed, string name, string target);

    /// <summary>
    /// Replaces the Active list's order with <paramref name="activeOrder" /> (for example an auto-sorted order), keeping
    /// who is active.
    /// </summary>
    ModLoadOrder Reorder(ModLoadOrder loadOrder, IReadOnlyList<string> installed, IReadOnlyList<string> activeOrder);

    /// <summary>
    /// Makes exactly the installed mods of <paramref name="activeOrder" /> active, in that order (loading a named mod
    /// list); every other installed mod becomes inactive. Names that aren't installed are ignored.
    /// </summary>
    ModLoadOrder ApplyActive(ModLoadOrder loadOrder, IReadOnlyList<string> installed, IReadOnlyList<string> activeOrder);

    /// <summary>
    /// The load order as Save writes it: <c>Order</c> starts with the Active list, followed by the other entries
    /// (inactive or not installed mods) in their current order. <c>Disabled</c> stays as it is.
    /// </summary>
    ModLoadOrder Normalize(ModLoadOrder loadOrder, IReadOnlyList<string> installed);

    /// <summary>
    /// How many mods Save would change: those that became active or inactive, plus the fewest active mods that have to
    /// move to turn the saved Active list into the staged one.
    /// </summary>
    int CountChanges(ModLoadOrder saved, ModLoadOrder staged, IReadOnlyList<string> installed);
}