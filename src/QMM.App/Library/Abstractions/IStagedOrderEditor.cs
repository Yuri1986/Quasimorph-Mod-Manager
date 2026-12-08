using QMM.Core.Library.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// The library's edits of the staged load order (<see cref="IStagedLoadOrder" />), by intention: activate, deactivate,
/// move, stage a whole Active list, auto-sort and save. Every edit does nothing while the load order isn't known; the
/// library makes sure it is known first. Use it on the UI thread.
/// </summary>
public interface IStagedOrderEditor
{
    /// <summary>
    /// Activates <paramref name="names" />, at the end of the load order.
    /// </summary>
    void Activate(IReadOnlyList<string> names);

    /// <summary>
    /// Deactivates <paramref name="names" />.
    /// </summary>
    void Deactivate(IReadOnlyList<string> names);

    /// <summary>
    /// Drag and drop: moves the active mod <paramref name="name" /> to the place of the active mod
    /// <paramref name="anchor" />.
    /// </summary>
    void MoveTo(string name, string anchor);

    /// <summary>
    /// ↑ and ↓: moves the active mod <paramref name="name" /> by <paramref name="offset" /> places (negative is earlier).
    /// </summary>
    void MoveBy(string name, int offset);

    /// <summary>
    /// Stages exactly <paramref name="activeOrder" /> as the Active list; installed mods it doesn't name become inactive.
    /// </summary>
    void StageActiveOrder(IReadOnlyList<string> activeOrder);

    /// <summary>
    /// Auto-sort: puts every active mod after its dependencies among <paramref name="installedMods" />. A cycle is
    /// reported and changes nothing; an order that is already sorted is left alone, and a message says so.
    /// </summary>
    Task AutoSortAsync(IReadOnlyList<InstalledMod> installedMods);

    /// <summary>
    /// Save: writes the staged load order to <c>modprefs.json</c> through the operation guard (the Enable/disable
    /// operation), and reports a failure. <paramref name="saved" /> runs right after the write, while the operation is
    /// still tracked. When only the current mod list is out of date, nothing is written and <paramref name="saved" /> runs
    /// at once. Returns whether nothing is left unsaved (also when there was nothing to save).
    /// </summary>
    Task<bool> SaveAsync(Action saved);
}