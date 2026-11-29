using QMM.Core.Library.Models;

namespace QMM.App.Removal.Abstractions;

/// <summary>
/// What the UI runs to remove a mod: the operation guard, the confirmation, the removal and the dialogs that report
/// its outcome. The library view's Remove and the Problems panel's "keep one" call it.
/// </summary>
public interface IModRemovalWorkflow
{
    /// <summary>
    /// Removes <paramref name="mod" /> after the guard passes and the user confirms (manual mods too).
    /// </summary>
    /// <returns><see langword="true" /> when the folder was removed.</returns>
    Task<bool> RemoveAsync(InstalledMod mod, CancellationToken cancellationToken = default);
}