using QMM.App.Library.Models;
using QMM.Core.Library.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// The main window's staged load order: the edits of the Inactive and Active lists, kept in memory until Save writes
/// them to <c>modprefs.json</c> or Restore drops them (spec "Enable, disable and load order"). Register it as a
/// singleton: the library and the mod lists share it.
/// </summary>
public interface IStagedLoadOrder
{
    /// <summary>
    /// Raised after the staged or the saved load order changed.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// The staged load order; <see langword="null" /> exactly when the load order in <c>modprefs.json</c> isn't known
    /// (the game data folder isn't set).
    /// </summary>
    ModLoadOrder? Staged { get; }

    /// <summary>
    /// Moves on with every change of <see cref="Staged" /> (an edit, a scan, a save or Restore), also one that keeps the
    /// same instance, so Save can tell whether edits came in while it wrote the file.
    /// </summary>
    int Revision { get; }

    /// <summary>
    /// The UniqueModNames of the installed mods, in scan order.
    /// </summary>
    IReadOnlyList<string> Installed { get; }

    /// <summary>
    /// The staged Active list: the UniqueModNames the game would load, in load order.
    /// </summary>
    IReadOnlyList<string> ActiveNames { get; }

    /// <summary>
    /// The Active list of the load order in <c>modprefs.json</c> at the last scan or save: the UniqueModNames the game
    /// loads now, in load order.
    /// </summary>
    IReadOnlyList<string> SavedActiveNames { get; }

    /// <summary>
    /// How many mods Save would change: in the load order (<see cref="OrderChangeCount" />) plus in the current mod list
    /// (<see cref="ListChangeCount" />).
    /// </summary>
    int ChangeCount { get; }

    /// <summary>
    /// Whether there is anything to save.
    /// </summary>
    bool HasChanges { get; }

    /// <summary>
    /// How many mods the staged edits change in the load order.
    /// </summary>
    int OrderChangeCount { get; }

    /// <summary>
    /// Whether the staged load order differs from <c>modprefs.json</c>, so Save writes the file and Restore has
    /// something to drop.
    /// </summary>
    bool HasOrderChanges { get; }

    /// <summary>
    /// How many mods of the current mod list are no longer installed (removed during this run), so Save has to write
    /// the list even when the load order has no staged edits (issue #132).
    /// </summary>
    int ListChangeCount { get; }

    /// <summary>
    /// Sets <see cref="ListChangeCount" />; raises <see cref="Changed" /> only when it differs.
    /// </summary>
    void SetListChanges(int count);

    /// <summary>
    /// After a scan: takes <paramref name="saved" /> as the file's load order. The staged edits stay when
    /// <paramref name="edits" /> keeps them and there are any, otherwise the staged copy starts from the file. Kept edits
    /// take the file's entries for mods they don't mention (a mod installed meanwhile), so a new mod stays inactive.
    /// </summary>
    void Reset(ModLoadOrder? saved, IReadOnlyList<string> installed, StagedEdits edits);

    /// <summary>
    /// Changes the staged load order; does nothing while it isn't known.
    /// </summary>
    void Edit(Func<ModLoadOrder, ModLoadOrder> edit);

    /// <summary>
    /// The staged load order as Save writes it (the Active list first in <c>Order</c>), or <see langword="null" /> while
    /// it isn't known.
    /// </summary>
    ModLoadOrder? ToSave();

    /// <summary>
    /// After Save: <paramref name="written" /> is the file's load order, and also the staged one unless the staged load
    /// order changed since <paramref name="basis" /> (the <see cref="Revision" /> the save was taken from); such edits
    /// stay staged.
    /// </summary>
    void MarkSaved(ModLoadOrder written, int basis);

    /// <summary>
    /// Restore: drops the staged edits of the load order.
    /// </summary>
    void Restore();
}