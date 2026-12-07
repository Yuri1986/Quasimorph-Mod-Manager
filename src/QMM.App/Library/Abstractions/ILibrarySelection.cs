using QMM.App.Library.Models;
using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// The selection across a library's Inactive and Active lists: selecting in one list clears the other, so the column
/// buttons, the selection bars and Delete act on one list. The library keeps the mod shown in the details panel and
/// passes it in where it counts. Created by <see cref="ILibrarySelectionFactory" />; the library owns (and disposes)
/// it. Call it on the UI thread.
/// </summary>
public interface ILibrarySelection : IDisposable
{
    /// <summary>
    /// Raised whenever the selected rows of either list change, also while the selection syncs the lists.
    /// </summary>
    event EventHandler? SelectionChanged;

    /// <summary>
    /// Raised when the user selected rows in a list: the row selected last, which the details panel shows. The other
    /// list's selection is already cleared.
    /// </summary>
    event EventHandler<ModRowViewModel>? RowChosen;

    /// <summary>
    /// Selects <paramref name="row" /> alone, in the list it is in.
    /// </summary>
    /// <param name="row">The row.</param>
    void SelectAlone(ModRowViewModel row);

    /// <summary>
    /// The rows » (<paramref name="active" /> <see langword="false" />) or « (<see langword="true" />) moves: the selected
    /// rows of that list that can be active, in list order, or else <paramref name="selected" /> when it is in that
    /// list and can be active.
    /// </summary>
    /// <param name="active">Whether the rows come from the Active list.</param>
    /// <param name="selected">The mod the details panel shows, or <see langword="null" />.</param>
    /// <returns>The rows; empty when there are none.</returns>
    IReadOnlyList<ModRowViewModel> Targets(bool active, ModRowViewModel? selected);

    /// <summary>
    /// The rows the details panel's Remove and the Delete key remove: the selected rows of the list the selection is in,
    /// in list order, or else <paramref name="selected" />.
    /// </summary>
    /// <param name="selected">The mod the details panel shows, or <see langword="null" />.</param>
    /// <returns>The rows; empty when there are none.</returns>
    IReadOnlyList<ModRowViewModel> RowsToRemove(ModRowViewModel? selected);

    /// <summary>
    /// Notes the selection by folder, before a scan replaces the rows.
    /// </summary>
    /// <param name="selected">The mod the details panel shows, or <see langword="null" />.</param>
    /// <returns>The selection by folder.</returns>
    LibrarySelectionSnapshot Capture(ModRowViewModel? selected);

    /// <summary>
    /// Selects the rows of <paramref name="snapshot" />'s folders again, once the lists show the new rows.
    /// </summary>
    /// <param name="rows">Every new row.</param>
    /// <param name="snapshot">The selection from <see cref="Capture" />.</param>
    /// <returns>The new row of the mod the details panel showed, or <see langword="null" />.</returns>
    ModRowViewModel? Restore(IReadOnlyList<ModRowViewModel> rows, LibrarySelectionSnapshot snapshot);

    /// <summary>
    /// Empties both lists and their selection, without raising <see cref="RowChosen" />.
    /// </summary>
    void Clear();
}