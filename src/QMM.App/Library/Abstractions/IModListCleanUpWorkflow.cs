using QMM.App.Library.Models;
using QMM.Core.Library.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Mods → Clean up mod list: removes the <c>modprefs.json</c> entries of mods that aren't installed, written at once.
/// Errors are shown, not thrown.
/// </summary>
public interface IModListCleanUpWorkflow
{
    /// <summary>
    /// Whether Clean up may start: there are no unsaved edits of the Active list (otherwise it says so, because Clean up
    /// writes the file at once) and the Clean up operation's guard passes.
    /// </summary>
    Task<bool> CanStartAsync(bool hasUnsavedChanges);

    /// <summary>
    /// Scans the mods folder, removes the entries of mods that aren't installed and hands the fresh library to
    /// <paramref name="show" />. An empty scan removes nothing (a missing or unplugged mods folder would otherwise empty
    /// the whole load order). It shows no dialog, so the caller can show the report with <see cref="ShowReportAsync" />
    /// once the clean-up no longer counts as running.
    /// </summary>
    /// <returns>What to report: what was removed, or why nothing was; <see langword="null" /> when there is nothing to
    /// report (the game data folder isn't set).</returns>
    Task<ModListCleanUpReport?> CleanUpAsync(Action<LibrarySnapshot> show);

    /// <summary>
    /// Shows what <see cref="CleanUpAsync" /> reported.
    /// </summary>
    Task ShowReportAsync(ModListCleanUpReport report);
}