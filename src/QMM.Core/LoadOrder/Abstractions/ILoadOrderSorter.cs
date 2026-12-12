using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Models;

namespace QMM.Core.LoadOrder.Abstractions;

/// <summary>
/// Auto-sort (spec "Enable, disable and load order"): a stable topological sort that puts every mod after all of its
/// <c>Dependencies</c> and otherwise keeps the current order. Cycles are reported, not guessed.
/// </summary>
public interface ILoadOrderSorter
{
    /// <summary>
    /// Sorts <paramref name="order" /> by the dependencies of the installed <paramref name="mods" />. Installed mods
    /// missing from <paramref name="order" /> are appended first, in the order given. Dependencies on names that
    /// aren't in the list are ignored (the library's warnings report them).
    /// </summary>
    LoadOrderSortResult Sort(IReadOnlyList<string> order, IReadOnlyList<InstalledMod> mods);
}