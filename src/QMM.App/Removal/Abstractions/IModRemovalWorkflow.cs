using QMM.Core.Library.Models;

namespace QMM.App.Removal.Abstractions;

/// <summary>
/// What the UI runs to remove a mod: the operation guard, the confirmation, the removal and the dialogs that report
/// its outcome. The library view's Remove (one row or the selected rows) and the details panel's Remove and "Keep this
/// copy" call it.
/// </summary>
public interface IModRemovalWorkflow
{
    /// <summary>
    /// Removes <paramref name="mod" /> after the guard passes and the user confirms (manual mods too).
    /// </summary>
    /// <returns><see langword="true" /> when the folder was removed.</returns>
    Task<bool> RemoveAsync(InstalledMod mod, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes every mod in <paramref name="mods" /> after one guard check and one confirmation that lists them. A mod
    /// that can't be removed doesn't stop the others; the failures and notes are shown together at the end.
    /// </summary>
    /// <returns>How many folders were removed.</returns>
    Task<int> RemoveAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken = default);
}