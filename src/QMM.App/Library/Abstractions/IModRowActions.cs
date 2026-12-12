using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// What a library row's commands need from the library it belongs to: the staged load-order edits, Remove (followed
/// by a scan) and which rows its Back up acts on. The library view model implements it.
/// </summary>
public interface IModRowActions
{
    /// <summary>
    /// Double-click: moves the row to the other list (staged).
    /// </summary>
    Task ToggleActiveAsync(ModRowViewModel row);

    /// <summary>
    /// Moves the active row one place up in the load order (staged).
    /// </summary>
    void MoveUp(ModRowViewModel row);

    /// <summary>
    /// Moves the active row one place down in the load order (staged).
    /// </summary>
    void MoveDown(ModRowViewModel row);

    /// <summary>
    /// The rows the row's Back up acts on: every selected row of its list, in list order, when it is one of several
    /// selected; otherwise the row alone.
    /// </summary>
    IReadOnlyList<ModRowViewModel> RowsToBackUp(ModRowViewModel row);

    /// <summary>
    /// Removes the row's mod after a confirmation.
    /// </summary>
    Task RemoveAsync(ModRowViewModel row);
}