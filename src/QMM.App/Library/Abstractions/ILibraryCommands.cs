namespace QMM.App.Library.Abstractions;

/// <summary>
/// What other parts of the main window ask the library to do: scan again after they changed the mods folder, stage a
/// named mod list, and save the staged load order. The one library view model of the main window implements it. Call
/// it on the UI thread.
/// </summary>
public interface ILibraryCommands
{
    /// <summary>
    /// Refresh: scans again, through the operation guard (the Scan operation), as the Refresh button does (it runs the
    /// same command, so the button shows the refresh as running). Staged edits are kept.
    /// </summary>
    Task RefreshAsync();

    /// <summary>
    /// Stages exactly <paramref name="activeOrder" /> as the Active list (loading a named mod list); installed mods it
    /// doesn't name become inactive. Returns whether it was staged (the load order must be known; see the guard).
    /// </summary>
    Task<bool> StageActiveOrderAsync(IReadOnlyList<string> activeOrder);

    /// <summary>
    /// Saves the staged load order when there are changes. Returns whether nothing is left unsaved.
    /// </summary>
    Task<bool> SaveChangesAsync();
}