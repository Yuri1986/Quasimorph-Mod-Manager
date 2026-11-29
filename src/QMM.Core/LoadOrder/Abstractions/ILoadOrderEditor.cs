using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Models;

namespace QMM.Core.LoadOrder.Abstractions;

/// <summary>
/// Pure edits of the game's load order. Entries for mods that aren't installed keep their place in every edit except
/// <see cref="CleanUp" />, which is the only one that removes them.
/// </summary>
public interface ILoadOrderEditor
{
    /// <summary>
    /// Removes <paramref name="uniqueModName" /> from <c>Disabled</c> (enable) or adds it once (disable). <c>Order</c>
    /// is unchanged.
    /// </summary>
    ModLoadOrder SetEnabled(ModLoadOrder loadOrder, string uniqueModName, bool enabled);

    /// <summary>
    /// Moves <paramref name="uniqueModName" /> right before or after <paramref name="anchor" /> in <c>Order</c>. A name
    /// that isn't in <c>Order</c> is inserted; when the anchor isn't in <c>Order</c> the name goes to the end.
    /// </summary>
    ModLoadOrder Move(ModLoadOrder loadOrder, string uniqueModName, string anchor, LoadOrderPlacement placement);

    /// <summary>
    /// Removes the <c>Order</c> and <c>Disabled</c> entries whose name isn't in <paramref name="installed" />.
    /// </summary>
    ModLoadOrder CleanUp(ModLoadOrder loadOrder, IReadOnlySet<string> installed);
}