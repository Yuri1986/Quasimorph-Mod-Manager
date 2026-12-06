using QMM.Core.Library.Models;

namespace QMM.Core.LoadOrder.Abstractions;

/// <summary>
/// Pure edits of the game's load order.
/// </summary>
public interface ILoadOrderEditor
{
    /// <summary>
    /// Removes the <c>Order</c> and <c>Disabled</c> entries whose name isn't in <paramref name="installed" />.
    /// </summary>
    ModLoadOrder CleanUp(ModLoadOrder loadOrder, IReadOnlySet<string> installed);
}