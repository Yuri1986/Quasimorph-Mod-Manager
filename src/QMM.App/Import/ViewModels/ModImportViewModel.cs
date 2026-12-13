using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Import.Abstractions;
using QMM.App.Library.Abstractions;

namespace QMM.App.Import.ViewModels;

/// <summary>
/// Mods → Add from archive, Mods → Add folder, and files or folders dropped on the main window. One import runs at a
/// time; the library is scanned again after a mod was installed. Register it as a singleton (the busy state is
/// shared by the menu and the window).
/// </summary>
public sealed partial class ModImportViewModel : ObservableObject
{
    /// <summary>
    /// The file types the archive picker offers.
    /// </summary>
    public static readonly IReadOnlyList<FilePickerFilter> ArchiveFilters =
        [new FilePickerFilter("Mod archives (.zip, .tar.gz, .tgz)", ["*.zip", "*.tar.gz", "*.tgz"])];

    private readonly IModImportWorkflow _workflow;
    private readonly IFilePickerService _pickers;
    private readonly ILibraryCommands _library;

    public ModImportViewModel(
        IModImportWorkflow workflow,
        IFilePickerService pickers,
        ILibraryCommands library)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        ArgumentNullException.ThrowIfNull(pickers);
        ArgumentNullException.ThrowIfNull(library);
        _workflow = workflow;
        _pickers = pickers;
        _library = library;
        AddFromArchiveCommand = new AsyncRelayCommand(AddFromArchiveAsync, () => !IsBusy);
        AddFolderCommand = new AsyncRelayCommand(AddFolderAsync, () => !IsBusy);
        ImportDroppedCommand = new AsyncRelayCommand<IReadOnlyList<string>>(ImportPathsAsync, _ => !IsBusy);
    }

    /// <summary>
    /// Mods → Add from archive: picks one or more <c>.zip</c>, <c>.tar.gz</c> or <c>.tgz</c> files and imports them one
    /// after another, with one summary at the end.
    /// </summary>
    public IAsyncRelayCommand AddFromArchiveCommand { get; }

    /// <summary>
    /// Mods → Add folder: picks an unpacked mod folder and imports a copy of it.
    /// </summary>
    public IAsyncRelayCommand AddFolderCommand { get; }

    /// <summary>
    /// Imports dropped paths in order: a folder like Add folder, anything else like Add from archive, with one summary
    /// at the end.
    /// </summary>
    public IAsyncRelayCommand<IReadOnlyList<string>> ImportDroppedCommand { get; }

    /// <summary>
    /// Whether an import is running.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddFromArchiveCommand), nameof(AddFolderCommand), nameof(ImportDroppedCommand))]
    public partial bool IsBusy { get; private set; }

    private Task AddFromArchiveAsync() => PickAndImportAsync(
        () => _pickers.PickFilesAsync("Add mods from archives", ArchiveFilters),
        paths => _workflow.ImportArchivesAsync(paths));

    private Task AddFolderAsync() => PickAndImportAsync(
        async () => await _pickers.PickFolderAsync("Add a mod folder") is { } folder ? [folder] : [],
        paths => _workflow.ImportFolderAsync(paths[0]));

    // Busy from the picker on: a second command can't open another picker whose paths would then be dropped.
    private async Task PickAndImportAsync(
        Func<Task<IReadOnlyList<string>>> pick,
        Func<IReadOnlyList<string>, Task<bool>> import)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            if (await pick() is { Count: > 0 } paths)
            {
                await ImportAsync(paths, import);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ImportPathsAsync(IReadOnlyList<string>? paths)
    {
        if (paths is null || paths.Count == 0 || IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            // A dropped path's kind is the workflow's to find out, off the UI thread.
            await ImportAsync(paths, dropped => _workflow.ImportDroppedAsync(dropped));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ImportAsync(IReadOnlyList<string> paths, Func<IReadOnlyList<string>, Task<bool>> import)
    {
        if (await import(paths))
        {
            await _library.RefreshAsync();
        }
    }
}