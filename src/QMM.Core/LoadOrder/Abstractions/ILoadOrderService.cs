using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Models;
using QMM.Core.ModPrefs.Exceptions;

namespace QMM.Core.LoadOrder.Abstractions;

/// <summary>
/// Applies load-order edits to the game's <c>modprefs.json</c> through <c>IModPrefsStore</c> (backup, atomic write,
/// unknown keys kept, a write that changes nothing skipped). Each edit applies to the file as it is now, not to an
/// older scan. Callers run the operation guard first.
/// </summary>
/// <remarks>Every method throws <see cref="ModPrefsUnreadableException" /> when the file can't be read; it is left unchanged.</remarks>
public interface ILoadOrderService
{
    /// <summary>
    /// Enables or disables a mod.
    /// </summary>
    /// <returns>The load order now in the file; <see langword="null" /> when the game data folder isn't set.</returns>
    Task<ModLoadOrder?> SetEnabledAsync(string uniqueModName, bool enabled, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves a mod before or after another one.
    /// </summary>
    /// <returns>The load order now in the file; <see langword="null" /> when the game data folder isn't set.</returns>
    Task<ModLoadOrder?> MoveAsync(
        string uniqueModName,
        string anchor,
        LoadOrderPlacement placement,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sorts the load order by the installed mods' dependencies. Nothing is written when there are cycles.
    /// </summary>
    Task<AutoSortResult> AutoSortAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes the entries for mods that aren't among <paramref name="mods" />.
    /// </summary>
    Task<CleanUpResult> CleanUpAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken = default);
}