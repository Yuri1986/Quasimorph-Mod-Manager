using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Library.Abstractions;
using QMM.App.ModLists.Abstractions;
using QMM.App.Queue.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Exceptions;
using QMM.Core.ModLists.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Core.Storage.Exceptions;

namespace QMM.App.ModLists.ViewModels;

/// <summary>
/// The top bar's Mod list ▾ (spec "Mod lists"): the current list's name, the saved lists to load, Save current as new
/// list..., Import from file... and Export to file.... Save in the status bar also writes the current list.
/// </summary>
public sealed partial class ModListMenuViewModel : ObservableObject, IDisposable
{
    /// <summary>
    /// The name of the first list, which the first Save creates.
    /// </summary>
    public const string DefaultName = "Default";

    private static readonly FilePickerFilter ListFilter = new("QMM mod list", ["*.json"]);

    private readonly IModListSession _session;
    private readonly IModListComposer _composer;
    private readonly IModListFiles _files;
    private readonly ILibraryState _library;
    private readonly ILibraryCommands _libraryCommands;
    private readonly IDialogService _dialogs;
    private readonly IFilePickerService _picker;
    private readonly IModInputClassifier _classifier;
    private readonly IAddToQueueWorkflow _queue;
    private readonly IStatusNotes _notes;
    private readonly IShortListFormatter _shortList;
    private readonly IModPageLinks _pageLinks;
    private readonly ILogger<ModListMenuViewModel> _logger;

    // The list "Save as" has just written, while it saves the load order (see OnLoadOrderSaved).
    private ModList? _savingAs;

    public ModListMenuViewModel(
        IModListSession session,
        IModListComposer composer,
        IModListFiles files,
        ILibraryState library,
        ILibraryCommands libraryCommands,
        IDialogService dialogs,
        IFilePickerService picker,
        IModInputClassifier classifier,
        IAddToQueueWorkflow queue,
        IStatusNotes notes,
        IShortListFormatter shortList,
        IModPageLinks pageLinks,
        ILogger<ModListMenuViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(composer);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(libraryCommands);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(classifier);
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(shortList);
        ArgumentNullException.ThrowIfNull(pageLinks);
        ArgumentNullException.ThrowIfNull(logger);
        _session = session;
        _composer = composer;
        _files = files;
        _library = library;
        _libraryCommands = libraryCommands;
        _dialogs = dialogs;
        _picker = picker;
        _classifier = classifier;
        _queue = queue;
        _notes = notes;
        _shortList = shortList;
        _pageLinks = pageLinks;
        _logger = logger;

        LoadListCommand = new AsyncRelayCommand<ModListItemViewModel>(item => item is null ? Task.CompletedTask : LoadByNameAsync(item.Name));
        SaveAsCommand = new AsyncRelayCommand(SaveAsAsync);
        ImportCommand = new AsyncRelayCommand(ImportAsync);
        ExportCommand = new AsyncRelayCommand(ExportAsync);
        _session.Changed += OnSessionChanged;
        _library.LoadOrderSaved += OnLoadOrderSaved;
        ShowLists();
    }

    /// <summary>
    /// The saved lists, the current one checked.
    /// </summary>
    public ObservableCollection<ModListItemViewModel> Lists { get; } = [];

    /// <summary>
    /// Whether any list is saved yet.
    /// </summary>
    public bool HasLists => Lists.Count > 0;

    /// <summary>
    /// The current list's name, shown on the button ("Default" until the first Save).
    /// </summary>
    public string CurrentName => _session.Current ?? DefaultName;

    /// <summary>
    /// Loads a list: stages its mods as the Active list and offers to queue the missing ones.
    /// </summary>
    public IAsyncRelayCommand<ModListItemViewModel> LoadListCommand { get; }

    /// <summary>
    /// Save current as new list...: names the Active list as a new list, makes it current and saves.
    /// </summary>
    public IAsyncRelayCommand SaveAsCommand { get; }

    /// <summary>
    /// Import from file...: adds a shared list and loads it.
    /// </summary>
    public IAsyncRelayCommand ImportCommand { get; }

    /// <summary>
    /// Export to file...: writes the Active list, with Workshop and GitHub sources, as the current list.
    /// </summary>
    public IAsyncRelayCommand ExportCommand { get; }

    /// <summary>
    /// Reads the saved lists (once, when the main window opens); a problem with the file becomes a status-bar note.
    /// </summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await _session.LoadAsync(cancellationToken);
        if (_session.Problem is { } problem)
        {
            _notes.Add(problem);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _session.Changed -= OnSessionChanged;
        _library.LoadOrderSaved -= OnLoadOrderSaved;
    }

    private void OnSessionChanged(object? sender, EventArgs e) => ShowLists();

    private void ShowLists()
    {
        Lists.Clear();
        foreach (var list in _session.Lists)
        {
            var isCurrent = string.Equals(list.Name, _session.Current, StringComparison.OrdinalIgnoreCase);
            Lists.Add(new ModListItemViewModel(list, isCurrent, LoadListCommand));
        }

        OnPropertyChanged(nameof(HasLists));
        OnPropertyChanged(nameof(CurrentName));
    }

    // Save wrote modprefs.json: the current list follows what was written, not edits staged while it was written (they
    // stay unsaved, and the next Save brings them to the list too). During "Save as" the list was just written with the
    // same content, so it isn't written twice.
    // An event handler can't pass an exception on, so one that PersistAsync doesn't handle is logged here.
    private async void OnLoadOrderSaved(object? sender, EventArgs e)
    {
        try
        {
            await PersistAsync(() =>
            {
                var list = _composer.Compose(CurrentName, _library.SavedActiveNames, _library.InstalledMods);
                return _savingAs is { } saved && IsSameList(saved, list)
                    ? Task.CompletedTask
                    : _session.PutAsync(list, makeCurrent: true);
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Couldn't update the current mod list after saving the load order");
        }
    }

    private bool IsSameList(ModList saved, ModList list) =>
        string.Equals(saved.Name, list.Name, StringComparison.Ordinal)
        && string.Equals(_session.Current, list.Name, StringComparison.Ordinal)
        && saved.Mods.SequenceEqual(list.Mods);

    private ModList Compose(string name) => _composer.Compose(name, _library.ActiveNames, _library.InstalledMods);

    private async Task LoadByNameAsync(string name)
    {
        if (_session.Find(name) is not { } list || !await _libraryCommands.StageActiveOrderAsync([.. list.Mods.Select(mod => mod.UniqueModName)]))
        {
            return;
        }

        await PersistAsync(() => _session.SetCurrentAsync(list.Name));
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Loaded the mod list {ModList}", list.Name);
        }

        await OfferMissingAsync(list);
    }

    private async Task OfferMissingAsync(ModList list)
    {
        var missing = _composer.Missing(list, _library.InstalledMods);
        if (missing.Count == 0)
        {
            return;
        }

        var downloadable = missing.Where(entry => entry.CanDownload).ToList();
        var message = new StringBuilder(string.Create(
            CultureInfo.CurrentCulture,
            $"{Mods(missing.Count)} of “{list.Name}” {(missing.Count == 1 ? "isn't" : "aren't")} installed:"));
        foreach (var line in _shortList.Lines([.. missing.Select(Describe)]))
        {
            message.Append('\n').Append(line);
        }

        if (downloadable.Count == 0)
        {
            await _dialogs.ShowMessageAsync("Mods missing", message.ToString());
            return;
        }

        message.Append(CultureInfo.CurrentCulture, $"\n\nQueue {(downloadable.Count == 1 ? "the one" : $"the {downloadable.Count}")} QMM can download? They join the Active list once installed.");
        if (!await _dialogs.ConfirmAsync("Mods missing", message.ToString(), "Queue for download", "Not now"))
        {
            return;
        }

        var inputs = _classifier.Classify(string.Join("\n", downloadable.Select(QueueInput)))
            .Where(input => input.Kind != ModInputKind.Rejected)
            .ToList();
        await _queue.AddInputsAsync(inputs);
    }

    private async Task SaveAsAsync()
    {
        if (!_library.IsLoadOrderKnown)
        {
            await _dialogs.ShowMessageAsync(
                "Save mod list",
                "The load order isn't known yet: set the game data folder and refresh, then save the list.");
            return;
        }

        var name = await _dialogs.ShowDialogAsync(new SaveModListViewModel(
            [.. _session.Lists.Select(list => list.Name)],
            _session.Current is null ? DefaultName : string.Empty));
        if (name is null)
        {
            return;
        }

        var list = Compose(name);
        if (!await PersistAsync(() => _session.PutAsync(list, makeCurrent: true)))
        {
            return;
        }

        _savingAs = list;
        try
        {
            await _libraryCommands.SaveChangesAsync();
        }
        finally
        {
            _savingAs = null;
        }
    }

    private async Task ImportAsync()
    {
        if (await _picker.PickFileAsync("Import mod list", [ListFilter]) is not { } path)
        {
            return;
        }

        ModList list;
        try
        {
            list = await _files.ImportAsync(path);
        }
        catch (ModListFileException exception)
        {
            _logger.LogWarning(exception, "Couldn't import the mod list {Path}", path);
            await _dialogs.ShowErrorAsync("Can't import the mod list", exception.Message);
            return;
        }

        list = list with { Name = _composer.UniqueName(list.Name, _session.Lists) };
        if (await PersistAsync(() => _session.PutAsync(list, makeCurrent: false)))
        {
            await LoadByNameAsync(list.Name);
        }
    }

    private async Task ExportAsync()
    {
        var name = CurrentName;
        var path = await _picker.SaveFileAsync(
            "Export mod list",
            FileNameFor(name) + ".json",
            [ListFilter, new FilePickerFilter("All files", ["*"])]);
        if (path is null)
        {
            return;
        }

        try
        {
            await _files.ExportAsync(path, Compose(name));
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Exported the mod list {ModList} to {Path}", name, path);
            }
        }
        catch (ModListFileException exception)
        {
            _logger.LogError(exception, "Couldn't export the mod list to {Path}", path);
            await _dialogs.ShowErrorAsync("Can't export the mod list", exception.Message);
        }
    }

    // Saves the lists file; the change itself already applies. Returns whether the file was written.
    private async Task<bool> PersistAsync(Func<Task> save)
    {
        try
        {
            await save();
            return true;
        }
        catch (Exception exception) when (exception is JsonFileException or IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Couldn't save the mod lists");
            await _dialogs.ShowErrorAsync("Can't save the mod lists", exception.Message);
            return false;
        }
    }

    private static string Mods(int count) =>
        count == 1 ? "1 mod" : string.Create(CultureInfo.CurrentCulture, $"{count} mods");

    private static string Describe(ModListEntry entry)
    {
        var title = entry.Title ?? entry.UniqueModName;
        return entry switch
        {
            { WorkshopId: { } id } => string.Create(CultureInfo.CurrentCulture, $"{title} (Workshop {id})"),
            { GitHubRepository: { } repository } => $"{title} (GitHub {repository})",
            _ => $"{title} (installed by hand, QMM can't download it)",
        };
    }

    // A GitHub entry's repository is "owner/repo" (checked when the list was read).
    private string QueueInput(ModListEntry entry)
    {
        if (entry.WorkshopId is { } id)
        {
            return id.ToString(CultureInfo.InvariantCulture);
        }

        var parts = entry.GitHubRepository!.Split('/', 2);
        return _pageLinks.GitHubRepositoryPage(parts[0], parts[1]).AbsoluteUri;
    }

    // The same characters are replaced on every OS, so a name gives the same file name everywhere.
    private static string FileNameFor(string name)
    {
        var builder = new StringBuilder(name.Length);
        foreach (var character in name.Trim())
        {
            builder.Append(char.IsControl(character) || "<>:\"/\\|?*".Contains(character, StringComparison.Ordinal) ? '_' : character);
        }

        return builder.Length == 0 ? DefaultName : builder.ToString();
    }
}