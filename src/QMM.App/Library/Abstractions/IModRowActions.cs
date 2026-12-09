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
    /// Pins the row's GitHub or Workshop mod to the release or copy it has installed.
    /// </summary>
    Task PinAsync(ModRowViewModel row);

    /// <summary>
    /// Unpins the row's GitHub or Workshop mod, so updates are offered again.
    /// </summary>
    Task UnpinAsync(ModRowViewModel row);

    /// <summary>
    /// Moves the active row one place up in the load order (staged).
    /// </summary>
    void MoveUp(ModRowViewModel row);

    /// <summary>
    /// Moves the active row one place down in the load order (staged).
    /// </summary>
    void MoveDown(ModRowViewModel row);

    /// <summary>
    /// Backs up the row's mod, or every selected mod of its list when the row is one of several selected.
    /// </summary>
    Task BackUpAsync(ModRowViewModel row);

    /// <summary>
    /// Removes the row's mod after a confirmation.
    /// </summary>
    Task RemoveAsync(ModRowViewModel row);
}