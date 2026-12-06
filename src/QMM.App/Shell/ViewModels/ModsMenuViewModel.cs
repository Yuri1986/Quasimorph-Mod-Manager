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
public sealed class ModsMenuViewModel
{
    public ModsMenuViewModel(
        OperationMarkersViewModel markers,
        LibraryViewModel library,
        ModImportViewModel import,
        DownloadQueueViewModel queue,
        ModUpdatesViewModel updates,
        IWorkshopBrowserOpener browser)
    {
        ArgumentNullException.ThrowIfNull(markers);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(import);
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(updates);
        ArgumentNullException.ThrowIfNull(browser);
        AddByIdCommand = queue.AddByIdCommand;
        AddFromArchiveCommand = import.AddFromArchiveCommand;
        AddFolderCommand = import.AddFolderCommand;
        OpenWorkshopBrowserCommand = new RelayCommand(browser.Show);
        ShowDownloadQueueCommand = queue.DownloadCommand;
        CheckForModUpdatesCommand = updates.CheckCommand;
        UpdateAllCommand = updates.UpdateAllCommand;
        SyncAllUnknownCommand = updates.SyncAllUnknownCommand;
        AutoSortLoadOrderCommand = library.AutoSortCommand;
        CleanUpModListCommand = library.CleanUpCommand;
        RefreshCommand = library.RefreshCommand;
        AddByIdMarker = markers[Operation.AddFromWorkshop];
        AddFromArchiveMarker = markers[Operation.Install];
        AddFolderMarker = markers[Operation.Install];
        ShowDownloadQueueMarker = markers[Operation.DownloadQueue];
        CheckForModUpdatesMarker = markers[Operation.CheckForModUpdates];
        UpdateAllMarker = markers[Operation.Update];
        SyncAllUnknownMarker = markers[Operation.SyncUnknown];
        AutoSortLoadOrderMarker = markers[Operation.Reorder];
        CleanUpModListMarker = markers[Operation.CleanUpModList];
        RefreshMarker = markers[Operation.Scan];
    }

    /// <summary>
    /// Mods → Add by ID/URL (guarded, through the queue's Add workflow).
    /// </summary>
    public ICommand AddByIdCommand { get; }

    /// <summary>
    /// Mods → Add from archive (guarded, through the import workflow).
    /// </summary>
    public ICommand AddFromArchiveCommand { get; }

    /// <summary>
    /// Mods → Add folder (guarded, through the import workflow).
    /// </summary>
    public ICommand AddFolderCommand { get; }

    /// <summary>
    /// Mods → Open Workshop browser (not guarded: opening it changes nothing).
    /// </summary>
    public ICommand OpenWorkshopBrowserCommand { get; }

    /// <summary>
    /// Mods → Download queue: downloads and installs the queued mods (guarded).
    /// </summary>
    public ICommand ShowDownloadQueueCommand { get; }

    /// <summary>
    /// Mods → Check for mod updates (guarded).
    /// </summary>
    public ICommand CheckForModUpdatesCommand { get; }

    /// <summary>
    /// Mods → Update all (guarded).
    /// </summary>
    public ICommand UpdateAllCommand { get; }

    /// <summary>
    /// Mods → Sync all unknown (guarded).
    /// </summary>
    public ICommand SyncAllUnknownCommand { get; }

    /// <summary>
    /// Mods → Auto-sort load order: puts every mod after its dependencies (guarded).
    /// </summary>
    public ICommand AutoSortLoadOrderCommand { get; }

    /// <summary>
    /// Mods → Clean up mod list: removes the entries for mods that aren't installed (guarded).
    /// </summary>
    public ICommand CleanUpModListCommand { get; }

    /// <summary>
    /// Mods → Refresh: scans the mods folder again (guarded).
    /// </summary>
    public ICommand RefreshCommand { get; }

    /// <summary>
    /// The marker of <see cref="AddByIdCommand" />.
    /// </summary>
    public OperationMarkerViewModel AddByIdMarker { get; }

    /// <summary>
    /// The marker of <see cref="AddFromArchiveCommand" />.
    /// </summary>
    public OperationMarkerViewModel AddFromArchiveMarker { get; }

    /// <summary>
    /// The marker of <see cref="AddFolderCommand" />.
    /// </summary>
    public OperationMarkerViewModel AddFolderMarker { get; }

    /// <summary>
    /// The marker of <see cref="ShowDownloadQueueCommand" />.
    /// </summary>
    public OperationMarkerViewModel ShowDownloadQueueMarker { get; }

    /// <summary>
    /// The marker of <see cref="CheckForModUpdatesCommand" />.
    /// </summary>
    public OperationMarkerViewModel CheckForModUpdatesMarker { get; }

    /// <summary>
    /// The marker of <see cref="UpdateAllCommand" />.
    /// </summary>
    public OperationMarkerViewModel UpdateAllMarker { get; }

    /// <summary>
    /// The marker of <see cref="SyncAllUnknownCommand" />.
    /// </summary>
    public OperationMarkerViewModel SyncAllUnknownMarker { get; }

    /// <summary>
    /// The marker of <see cref="AutoSortLoadOrderCommand" />.
    /// </summary>
    public OperationMarkerViewModel AutoSortLoadOrderMarker { get; }

    /// <summary>
    /// The marker of <see cref="CleanUpModListCommand" />.
    /// </summary>
    public OperationMarkerViewModel CleanUpModListMarker { get; }

    /// <summary>
    /// The marker of <see cref="RefreshCommand" />.
    /// </summary>
    public OperationMarkerViewModel RefreshMarker { get; }
}