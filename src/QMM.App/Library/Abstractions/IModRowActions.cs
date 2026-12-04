using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// What a library row's commands do; the library view model implements it.
/// </summary>
public interface IModRowActions
{
    /// <summary>
    /// Double-click: moves the row to the other list (staged).
    /// </summary>
    Task ToggleActiveAsync(ModRowViewModel row);

    /// <summary>
    /// Downloads and installs the newer version of the row's mod.
    /// </summary>
    Task UpdateAsync(ModRowViewModel row);

    /// <summary>
    /// Reinstalls the row's Workshop mod so QMM knows which version is installed.
    /// </summary>
    Task SyncAsync(ModRowViewModel row);

    /// <summary>
    /// Moves the active row one place up in the load order (staged).
    /// </summary>
    Task MoveUpAsync(ModRowViewModel row);

    /// <summary>
    /// Moves the active row one place down in the load order (staged).
    /// </summary>
    Task MoveDownAsync(ModRowViewModel row);

    /// <summary>
    /// Removes the row's mod after a confirmation.
    /// </summary>
    Task RemoveAsync(ModRowViewModel row);
}