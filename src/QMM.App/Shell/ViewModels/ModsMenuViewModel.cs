using System.Windows.Input;

using QMM.App.Shell.Models;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The Mods menu's commands.
/// </summary>
public sealed class ModsMenuViewModel
{
    /// <summary>
    /// Mods → Add by ID/URL.
    /// </summary>
    public ICommand AddByIdCommand { get; } = new UnavailableCommand("F13");

    /// <summary>
    /// Mods → Add from archive.
    /// </summary>
    public ICommand AddFromArchiveCommand { get; } = new UnavailableCommand("F16");

    /// <summary>
    /// Mods → Add folder.
    /// </summary>
    public ICommand AddFolderCommand { get; } = new UnavailableCommand("F16");

    /// <summary>
    /// Mods → Open Workshop browser.
    /// </summary>
    public ICommand OpenWorkshopBrowserCommand { get; } = new UnavailableCommand("F19");

    /// <summary>
    /// Mods → Download queue.
    /// </summary>
    public ICommand ShowDownloadQueueCommand { get; } = new UnavailableCommand("F13");

    /// <summary>
    /// Mods → Check for mod updates.
    /// </summary>
    public ICommand CheckForModUpdatesCommand { get; } = new UnavailableCommand("F18");

    /// <summary>
    /// Mods → Update all.
    /// </summary>
    public ICommand UpdateAllCommand { get; } = new UnavailableCommand("F18");

    /// <summary>
    /// Mods → Sync all unknown.
    /// </summary>
    public ICommand SyncAllUnknownCommand { get; } = new UnavailableCommand("F18");

    /// <summary>
    /// Mods → Auto-sort load order.
    /// </summary>
    public ICommand AutoSortLoadOrderCommand { get; } = new UnavailableCommand("F15");

    /// <summary>
    /// Mods → Clean up mod list.
    /// </summary>
    public ICommand CleanUpModListCommand { get; } = new UnavailableCommand("F15");

    /// <summary>
    /// Mods → Refresh.
    /// </summary>
    public ICommand RefreshCommand { get; } = new UnavailableCommand("F14");
}