using System.Collections.Specialized;

using QMM.App.Library.ViewModels;
using QMM.Core.Library.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// What other parts of the main window read from the library: its rows, the installed mods and the staged load order.
/// The one library view model of the main window implements it. Read it on the UI thread.
/// </summary>
public interface ILibraryState
{
    /// <summary>
    /// Raised after Save wrote the staged load order to <c>modprefs.json</c>.
    /// </summary>
    event EventHandler? LoadOrderSaved;

    /// <summary>
    /// Raised for every change of <see cref="Mods" />; a scan replaces the rows one by one, so one scan raises it many
    /// times.
    /// </summary>
    event NotifyCollectionChangedEventHandler? ModsChanged;

    /// <summary>
    /// Every row, in scan order (read-only; see <see cref="ModsChanged" />).
    /// </summary>
    IReadOnlyList<ModRowViewModel> Mods { get; }

    /// <summary>
    /// The mods of the last scan, in scan order.
    /// </summary>
    IReadOnlyList<InstalledMod> InstalledMods { get; }

    /// <summary>
    /// Whether the load order is known (modprefs.json was read at the last scan).
    /// </summary>
    bool IsLoadOrderKnown { get; }

    /// <summary>
    /// The UniqueModNames of the Active list, in load order (staged).
    /// </summary>
    IReadOnlyList<string> ActiveNames { get; }

    /// <summary>
    /// The UniqueModNames of the Active list as <c>modprefs.json</c> holds it since the last scan or save, in load order.
    /// After a Save it differs from <see cref="ActiveNames" /> only by edits staged while the file was written.
    /// </summary>
    IReadOnlyList<string> SavedActiveNames { get; }

    /// <summary>
    /// Whether Apply to game has anything to write (see <see cref="ChangeCount" />).
    /// </summary>
    bool HasChanges { get; }

    /// <summary>
    /// The number of changed mods, in the load order and in the current mod list.
    /// </summary>
    int ChangeCount { get; }
}