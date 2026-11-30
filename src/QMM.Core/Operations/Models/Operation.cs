namespace QMM.Core.Operations.Models;

/// <summary>
/// A command that reads or changes mods, and so passes the operation guard before it runs. Each one declares its
/// settings and whether the game must be closed in the <c>IOperationRequirementsCatalogue</c>.
/// </summary>
public enum Operation
{
    /// <summary>
    /// Scan the mods folder (Mods → Refresh).
    /// </summary>
    Scan,

    /// <summary>
    /// Add Workshop mods by ID or URL to the download queue.
    /// </summary>
    AddFromWorkshop,

    /// <summary>
    /// Add GitHub repositories by URL to the download queue (no SteamCMD needed).
    /// </summary>
    AddFromGitHub,

    /// <summary>
    /// Install from an archive or a folder.
    /// </summary>
    Install,

    /// <summary>
    /// Run the download queue, which installs what it downloads.
    /// </summary>
    DownloadQueue,

    /// <summary>
    /// Check the installed mods for updates.
    /// </summary>
    CheckForModUpdates,

    /// <summary>
    /// Update installed mods.
    /// </summary>
    Update,

    /// <summary>
    /// Reinstall the Workshop mods with an unknown baseline, so they get one.
    /// </summary>
    SyncUnknown,

    /// <summary>
    /// Enable or disable mods in <c>modprefs.json</c>.
    /// </summary>
    EnableDisable,

    /// <summary>
    /// Change the load order, by hand or with auto-sort.
    /// </summary>
    Reorder,

    /// <summary>
    /// Remove entries for missing mods from <c>modprefs.json</c>.
    /// </summary>
    CleanUpModList,

    /// <summary>
    /// Remove installed mods.
    /// </summary>
    Remove,

    /// <summary>
    /// Launch the game.
    /// </summary>
    Launch,

    /// <summary>
    /// Show the mods that failed to load, from <c>Player.log</c>.
    /// </summary>
    LoadFailurePanel,

    /// <summary>
    /// Open the mods folder in the OS file manager.
    /// </summary>
    OpenModsFolder,

    /// <summary>
    /// Open the game data folder in the OS file manager.
    /// </summary>
    OpenGameDataFolder,
}