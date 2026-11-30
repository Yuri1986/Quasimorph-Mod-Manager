using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using QMM.App.Import.ViewModels;
using QMM.App.Library.ViewModels;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.Operations.ViewModels;
using QMM.App.Queue.ViewModels;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.Core.Operations.Models;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The Mods menu's commands, and the ⚠ marker of each item that runs a guarded operation.
/// </summary>
public sealed class ModsMenuViewModel(
    OperationMarkersViewModel markers,
    LibraryViewModel library,
    ModImportViewModel import,
    DownloadQueueViewModel queue,
    ModUpdatesViewModel updates,
    IWorkshopBrowserOpener browser)
{
    /// <summary>
    /// Mods → Add by ID/URL (guarded, through the queue's Add workflow).
    /// </summary>
    public ICommand AddByIdCommand { get; } = queue.AddByIdCommand;

    /// <summary>
    /// Mods → Add from archive (guarded, through the import workflow).
    /// </summary>
    public ICommand AddFromArchiveCommand { get; } = import.AddFromArchiveCommand;

    /// <summary>
    /// Mods → Add folder (guarded, through the import workflow).
    /// </summary>
    public ICommand AddFolderCommand { get; } = import.AddFolderCommand;

    /// <summary>
    /// Mods → Open Workshop browser (not guarded: opening it changes nothing).
    /// </summary>
    public ICommand OpenWorkshopBrowserCommand { get; } = new RelayCommand(browser.Show);

    /// <summary>
    /// Mods → Download queue: downloads and installs the queued mods (guarded).
    /// </summary>
    public ICommand ShowDownloadQueueCommand { get; } = queue.DownloadCommand;

    /// <summary>
    /// Mods → Check for mod updates (guarded).
    /// </summary>
    public ICommand CheckForModUpdatesCommand { get; } = updates.CheckCommand;

    /// <summary>
    /// Mods → Update all (guarded).
    /// </summary>
    public ICommand UpdateAllCommand { get; } = updates.UpdateAllCommand;

    /// <summary>
    /// Mods → Sync all unknown (guarded).
    /// </summary>
    public ICommand SyncAllUnknownCommand { get; } = updates.SyncAllUnknownCommand;

    /// <summary>
    /// Mods → Auto-sort load order: puts every mod after its dependencies (guarded).
    /// </summary>
    public ICommand AutoSortLoadOrderCommand { get; } = library.AutoSortCommand;

    /// <summary>
    /// Mods → Clean up mod list: removes the entries for mods that aren't installed (guarded).
    /// </summary>
    public ICommand CleanUpModListCommand { get; } = library.CleanUpCommand;

    /// <summary>
    /// Mods → Refresh: scans the mods folder again (guarded).
    /// </summary>
    public ICommand RefreshCommand { get; } = library.RefreshCommand;

    /// <summary>
    /// The marker of <see cref="AddByIdCommand" />.
    /// </summary>
    public OperationMarkerViewModel AddByIdMarker { get; } = markers[Operation.AddFromWorkshop];

    /// <summary>
    /// The marker of <see cref="AddFromArchiveCommand" />.
    /// </summary>
    public OperationMarkerViewModel AddFromArchiveMarker { get; } = markers[Operation.Install];

    /// <summary>
    /// The marker of <see cref="AddFolderCommand" />.
    /// </summary>
    public OperationMarkerViewModel AddFolderMarker { get; } = markers[Operation.Install];

    /// <summary>
    /// The marker of <see cref="ShowDownloadQueueCommand" />.
    /// </summary>
    public OperationMarkerViewModel ShowDownloadQueueMarker { get; } = markers[Operation.DownloadQueue];

    /// <summary>
    /// The marker of <see cref="CheckForModUpdatesCommand" />.
    /// </summary>
    public OperationMarkerViewModel CheckForModUpdatesMarker { get; } = markers[Operation.CheckForModUpdates];

    /// <summary>
    /// The marker of <see cref="UpdateAllCommand" />.
    /// </summary>
    public OperationMarkerViewModel UpdateAllMarker { get; } = markers[Operation.Update];

    /// <summary>
    /// The marker of <see cref="SyncAllUnknownCommand" />.
    /// </summary>
    public OperationMarkerViewModel SyncAllUnknownMarker { get; } = markers[Operation.SyncUnknown];

    /// <summary>
    /// The marker of <see cref="AutoSortLoadOrderCommand" />.
    /// </summary>
    public OperationMarkerViewModel AutoSortLoadOrderMarker { get; } = markers[Operation.Reorder];

    /// <summary>
    /// The marker of <see cref="CleanUpModListCommand" />.
    /// </summary>
    public OperationMarkerViewModel CleanUpModListMarker { get; } = markers[Operation.CleanUpModList];

    /// <summary>
    /// The marker of <see cref="RefreshCommand" />.
    /// </summary>
    public OperationMarkerViewModel RefreshMarker { get; } = markers[Operation.Scan];
}