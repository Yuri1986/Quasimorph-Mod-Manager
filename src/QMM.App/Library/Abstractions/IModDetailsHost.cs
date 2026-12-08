using CommunityToolkit.Mvvm.Input;

using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// What the details panel needs from the library that shows it: the rows, the Remove of the current selection, and a
/// scan after it removed a mod. The library view model implements it.
/// </summary>
public interface IModDetailsHost
{
    /// <summary>
    /// Every row, in scan order (read-only, the same view as <see cref="ILibraryState.Mods" />).
    /// </summary>
    IReadOnlyList<ModRowViewModel> Mods { get; }

    /// <summary>
    /// The details panel's Remove and the Delete key: removes the selected mods of the list the selection is in.
    /// </summary>
    IAsyncRelayCommand RemoveSelectedCommand { get; }

    /// <summary>
    /// The rows the details panel's Back up acts on: the selected rows of the list the selection is in, in list order,
    /// or else the shown mod (the same rows Remove removes).
    /// </summary>
    IReadOnlyList<ModRowViewModel> SelectedRows();

    /// <summary>
    /// Scans the mods folder again after the details panel removed a mod; returns once the fresh library is shown.
    /// </summary>
    Task RescanAsync();
}