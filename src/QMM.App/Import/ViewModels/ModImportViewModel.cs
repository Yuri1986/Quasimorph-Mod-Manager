using System.IO.Abstractions;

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
    private readonly IFileSystem _fileSystem;
    private readonly ILibraryCommands _library;

    public ModImportViewModel(
        IModImportWorkflow workflow,
        IFilePickerService pickers,
        IFileSystem fileSystem,
        ILibraryCommands library)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        ArgumentNullException.ThrowIfNull(pickers);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(library);
        _workflow = workflow;
        _pickers = pickers;
        _fileSystem = fileSystem;
        _library = library;
        AddFromArchiveCommand = new AsyncRelayCommand(AddFromArchiveAsync, () => !IsBusy);
        AddFolderCommand = new AsyncRelayCommand(AddFolderAsync, () => !IsBusy);
        ImportDroppedCommand = new AsyncRelayCommand<IReadOnlyList<string>>(ImportPathsAsync, _ => !IsBusy);
    }

    /// <summary>
    /// Mods → Add from archive: picks a <c>.zip</c>, <c>.tar.gz</c> or <c>.tgz</c> and imports it.
    /// </summary>
    public IAsyncRelayCommand AddFromArchiveCommand { get; }

    /// <summary>
    /// Mods → Add folder: picks an unpacked mod folder and imports a copy of it.
    /// </summary>
    public IAsyncRelayCommand AddFolderCommand { get; }

    /// <summary>
    /// Imports dropped paths in order: a folder like Add folder, anything else like Add from archive.
    /// </summary>
    public IAsyncRelayCommand<IReadOnlyList<string>> ImportDroppedCommand { get; }

    /// <summary>
    /// Whether an import is running.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddFromArchiveCommand), nameof(AddFolderCommand), nameof(ImportDroppedCommand))]
    public partial bool IsBusy { get; private set; }

    private Task AddFromArchiveAsync() =>
        PickAndImportAsync(() => _pickers.PickFileAsync("Add mods from an archive", ArchiveFilters));

    private Task AddFolderAsync() => PickAndImportAsync(() => _pickers.PickFolderAsync("Add a mod folder"));

    // Busy from the picker on: a second command can't open another picker whose path would then be dropped.
    private async Task PickAndImportAsync(Func<Task<string?>> pick)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            if (await pick() is { } path)
            {
                await ImportAsync([path]);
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
            await ImportAsync(paths);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ImportAsync(IReadOnlyList<string> paths)
    {
        var installed = false;
        foreach (var path in paths)
        {
            installed |= _fileSystem.Directory.Exists(path)
                ? await _workflow.ImportFolderAsync(path)
                : await _workflow.ImportArchiveAsync(path);
        }

        if (installed)
        {
            await _library.RefreshAsync();
        }
    }
}