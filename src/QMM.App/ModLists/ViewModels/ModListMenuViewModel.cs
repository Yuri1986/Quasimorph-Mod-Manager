using System.Collections.ObjectModel;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Library.Abstractions;
using QMM.App.ModLists.Abstractions;
using QMM.App.ModLists.Models;
using QMM.App.Shell.Abstractions;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;
using QMM.Core.Storage.Exceptions;

namespace QMM.App.ModLists.ViewModels;

/// <summary>
/// The top bar's Mod list ▾ (spec "Mod lists"): the current list's name, the saved lists to load, Save current as new
/// list..., New empty list..., Copy, Rename... and Delete... of the current list, Import from file... and Export to
/// file.... Apply to game in the status bar also writes the current list. "Default" can't be renamed or deleted. Loading,
/// importing or creating a list, or the fallback to "Default" after a delete, applies it to the game at once (issue
/// #174); changes not applied yet are first applied or discarded, as the user chooses.
/// </summary>
public sealed partial class ModListMenuViewModel : ObservableObject, IDisposable
{
    private static readonly ModListNamePrompt SaveAsPrompt = new(
        "Save mod list",
        "Save current mods as a new list",
        "The list holds the Active list in load order. Apply to game writes it to the game and to this list from now on.",
        "Save list");

    private static readonly ModListNamePrompt NewPrompt = new(
        "New mod list",
        "New empty mod list",
        "The new list starts with no active mods: every installed mod moves to Inactive, and the game gets it at once.",
        "Create list");

    private readonly IModListSession _session;
    private readonly IModListComposer _composer;
    private readonly IModListFileTransfer _transfer;
    private readonly IMissingModsOffer _missingOffer;
    private readonly ICurrentListTracker _tracker;
    private readonly ILibraryState _library;
    private readonly ILibraryCommands _libraryCommands;
    private readonly IDialogService _dialogs;
    private readonly IStatusNotes _notes;
    private readonly ILogger<ModListMenuViewModel> _logger;

    // Appended to a list's name by Copy (then " (2)", " (3)", ... while that name is taken).
    private const string CopySuffix = "_Copy";

    // The list "Save as" has just written, while it saves the load order (see OnLoadOrderSaved).
    private ModList? _savingAs;

    // The list being applied after it was loaded, while it saves the load order: it already holds what is written, and
    // also the mods that aren't installed, which composing it from the load order would drop (see OnLoadOrderSaved).
    private ModList? _applying;

    public ModListMenuViewModel(
        IModListSession session,
        IModListComposer composer,
        IModListFileTransfer transfer,
        IMissingModsOffer missingOffer,
        ICurrentListTracker tracker,
        ILibraryState library,
        ILibraryCommands libraryCommands,
        IDialogService dialogs,
        IStatusNotes notes,
        ILogger<ModListMenuViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(composer);
        ArgumentNullException.ThrowIfNull(transfer);
        ArgumentNullException.ThrowIfNull(missingOffer);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(libraryCommands);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(logger);
        _session = session;
        _composer = composer;
        _transfer = transfer;
        _missingOffer = missingOffer;
        _tracker = tracker;
        _library = library;
        _libraryCommands = libraryCommands;
        _dialogs = dialogs;
        _notes = notes;
        _logger = logger;

        LoadListCommand = new AsyncRelayCommand<ModListItemViewModel>(item => item is null ? Task.CompletedTask : LoadByNameAsync(item.Name));
        SaveAsCommand = new AsyncRelayCommand(SaveAsAsync);
        ImportCommand = new AsyncRelayCommand(ImportAsync);
        ExportCommand = new AsyncRelayCommand(ExportAsync);
        NewCommand = new AsyncRelayCommand(NewEmptyAsync);
        CopyCommand = new AsyncRelayCommand(CopyAsync, () => CurrentList is not null);
        RenameCommand = new AsyncRelayCommand(RenameAsync, () => ChangeableList is not null);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync, () => ChangeableList is not null);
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
    public string CurrentName => _session.Current ?? ModListNames.Default;

    /// <summary>
    /// Loads a list: makes its mods the Active list, applies it to the game and offers to queue the missing ones.
    /// </summary>
    public IAsyncRelayCommand<ModListItemViewModel> LoadListCommand { get; }

    /// <summary>
    /// Save current as new list...: names the Active list as a new list, makes it current and saves.
    /// </summary>
    public IAsyncRelayCommand SaveAsCommand { get; }

    /// <summary>
    /// Import from file...: adds a shared list and loads it (applied to the game).
    /// </summary>
    public IAsyncRelayCommand ImportCommand { get; }

    /// <summary>
    /// Export to file...: writes the Active list, with Workshop and GitHub sources, as the current list.
    /// </summary>
    public IAsyncRelayCommand ExportCommand { get; }

    /// <summary>
    /// New empty list...: a list with no active mods, made current; every installed mod becomes inactive, applied to the
    /// game.
    /// </summary>
    public IAsyncRelayCommand NewCommand { get; }

    /// <summary>
    /// Copy current list: the saved current list under its name with "_Copy" appended, made current. Available while a
    /// list is current.
    /// </summary>
    public IAsyncRelayCommand CopyCommand { get; }

    /// <summary>
    /// Rename current list...: available while a list other than "Default" is current.
    /// </summary>
    public IAsyncRelayCommand RenameCommand { get; }

    /// <summary>
    /// Delete current list...: after a confirmation, deletes it and loads "Default" (applied to the game). Available while
    /// a list other than "Default" is current.
    /// </summary>
    public IAsyncRelayCommand DeleteCommand { get; }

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
            var isCurrent = list.IsNamed(_session.Current);
            Lists.Add(new ModListItemViewModel(list, isCurrent, LoadListCommand));
        }

        OnPropertyChanged(nameof(HasLists));
        OnPropertyChanged(nameof(CurrentName));
        CopyCommand.NotifyCanExecuteChanged();
        RenameCommand.NotifyCanExecuteChanged();
        DeleteCommand.NotifyCanExecuteChanged();
    }

    // The saved current list, or null before the first Save.
    private ModList? CurrentList => _session.Current is { } current ? _session.Find(current) : null;

    // The current list when it may be renamed or deleted.
    private ModList? ChangeableList => CurrentList is { } list && !_session.IsProtected(list.Name) ? list : null;

    // Save wrote modprefs.json: the current list follows what was written, not edits staged while it was written (they
    // stay unsaved, and the next Save brings them to the list too). During "Save as" the list was just written with the
    // same content, so it isn't written twice. The list keeps its missing mods at their places, so they still join the
    // Active list once installed.
    // An event handler can't pass an exception on, so one that PersistAsync doesn't handle is logged here.
    private async void OnLoadOrderSaved(object? sender, EventArgs e)
    {
        try
        {
            if (_applying is { } applying && applying.IsNamed(_session.Current))
            {
                return;
            }

            await PersistAsync(() =>
            {
                var list = _composer.Compose(CurrentName, _library.SavedActiveNames, _library.InstalledMods);
                if (CurrentList is { } stored)
                {
                    list = _composer.KeepMissing(list, stored, _tracker.MissingNames);
                }

                return _savingAs is { } saved && IsSameList(saved, list)
                    ? Task.CompletedTask
                    : _session.PutAsCurrentAsync(list);
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Couldn't update the current mod list after saving the load order");
        }
    }

    private bool IsSameList(ModList saved, ModList list) =>
        saved.IsNamed(list.Name)
        && list.IsNamed(_session.Current)
        && saved.Mods.SequenceEqual(list.Mods);

    private ModList Compose(string name) => _composer.Compose(name, _library.ActiveNames, _library.InstalledMods);

    private async Task LoadByNameAsync(string name)
    {
        if (_session.Find(name) is not { } list || !await ResolveChangesAsync(list.Name))
        {
            return;
        }

        await LoadListAsync(list);
    }

    // Makes list the Active list and the current list, applies it to the game and offers its missing mods (queued, or
    // removed from the list, as the user chooses). When the load order can't be staged nothing changes; when applying is
    // refused (the guard) or fails, the list stays current and staged, so Apply to game can write it later.
    private async Task LoadListAsync(ModList list)
    {
        if (!await StageAsync(list))
        {
            return;
        }

        await PersistAsync(() => _session.SetCurrentAsync(list.Name));
        await ApplyAsync(list);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Loaded the mod list {ModList}", list.Name);
        }

        var answer = await _missingOffer.OfferAsync(list, _library.InstalledMods);
        if (answer.Choice == MissingModsChoice.RemoveFromList)
        {
            await RemoveMissingAsync(list.Name, answer.Missing);
        }
    }

    // "Remove from list" in the missing-mods offer: the entries it showed leave the stored list, the others keep their
    // order. The tracker follows the session, so they are no longer missing mods that later saves keep.
    private async Task RemoveMissingAsync(string name, IReadOnlyList<ModListEntry> missing)
    {
        if (_session.Find(name) is not { } stored)
        {
            return;
        }

        var trimmed = _composer.Without(stored, [.. missing.Select(entry => entry.UniqueModName)]);
        var count = stored.Mods.Count - trimmed.Mods.Count;
        if (count == 0)
        {
            return;
        }

        await PersistAsync(() => _session.PutAsync(trimmed));
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Removed {Count} missing mods from the mod list {ModList}", count, stored.Name);
        }
    }

    private Task<bool> StageAsync(ModList list) =>
        _libraryCommands.StageActiveOrderAsync([.. list.Mods.Select(mod => mod.UniqueModName)]);

    // Writes the staged load order of the list just loaded, which stays stored as it is.
    private async Task ApplyAsync(ModList list)
    {
        _tracker.ListLoaded();
        _applying = list;
        try
        {
            await _libraryCommands.SaveChangesAsync();
        }
        finally
        {
            _applying = null;
        }
    }

    // Before another list replaces the Active list: changes not applied yet are applied or discarded, as the user
    // chooses. Returns whether to go on.
    private async Task<bool> ResolveChangesAsync(string nextList)
    {
        if (!_library.HasChanges)
        {
            return true;
        }

        var count = _library.ChangeCount;
        var choice = await _dialogs.ChooseAsync(
            DialogKind.Question,
            "Apply your changes first?",
            string.Create(
                CultureInfo.CurrentCulture,
                $"The Active list has {count} {(count == 1 ? "change" : "changes")} that aren't applied to the game yet. Apply them to “{CurrentName}” before switching to “{nextList}”, or discard them?"),
            [
                new DialogChoice<ListSwitchChoice>("Apply and switch", ListSwitchChoice.ApplyAndSwitch),
                new DialogChoice<ListSwitchChoice>("Discard and switch", ListSwitchChoice.DiscardAndSwitch),
                new DialogChoice<ListSwitchChoice>("Cancel", ListSwitchChoice.Cancel),
            ]);
        return choice switch
        {
            ListSwitchChoice.ApplyAndSwitch => await _libraryCommands.SaveChangesAsync(),
            ListSwitchChoice.DiscardAndSwitch => true,
            _ => false,
        };
    }

    private async Task NewEmptyAsync()
    {
        if (await _dialogs.ShowDialogAsync(new ModListNameViewModel(NewPrompt, [.. _session.Lists.Select(list => list.Name)], string.Empty)) is not { } name
            || !await ResolveChangesAsync(name)
            || !await _libraryCommands.StageActiveOrderAsync([]))
        {
            return;
        }

        var list = new ModList(name, []);
        await PersistAsync(() => _session.PutAsCurrentAsync(list));
        await ApplyAsync(list);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Created the empty mod list {ModList}", name);
        }
    }

    private async Task CopyAsync()
    {
        if (CurrentList is not { } list)
        {
            return;
        }

        var copy = list with { Name = _composer.UniqueName(list.Name + CopySuffix, _session.Lists) };
        await PersistAsync(() => _session.PutAsCurrentAsync(copy));
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Copied the mod list {ModList} to {Copy}", list.Name, copy.Name);
        }
    }

    private async Task RenameAsync()
    {
        if (ChangeableList is not { } list)
        {
            return;
        }

        var prompt = new ModListNamePrompt("Rename mod list", $"Rename “{list.Name}”", "The list keeps its mods.", "Rename");
        var others = _session.Lists.Where(item => !ReferenceEquals(item, list)).Select(item => item.Name).ToList();
        if (await _dialogs.ShowDialogAsync(new ModListNameViewModel(prompt, others, list.Name)) is not { } name)
        {
            return;
        }

        await PersistAsync(() => _session.RenameAsync(list.Name, name));
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Renamed the mod list {ModList} to {NewName}", list.Name, name);
        }
    }

    private async Task DeleteAsync()
    {
        if (ChangeableList is not { } list
            || !await _dialogs.ConfirmAsync(
                "Delete mod list",
                $"Delete the mod list “{list.Name}”? Its saved mods are forgotten; the installed mods stay. QMM switches to “{ModListNames.Default}” and applies it to the game{(_library.HasChanges ? "; changes not applied yet are discarded" : string.Empty)}.",
                "Delete",
                "Cancel"))
        {
            return;
        }

        await PersistAsync(() => _session.DeleteAsync(list.Name));
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Deleted the mod list {ModList}", list.Name);
        }

        // Without a saved "Default" the Active list stays as it is, and the next Apply to game creates "Default" from it.
        if (CurrentList is { } fallback)
        {
            await LoadListAsync(fallback);
        }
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

        if (await AskNameAsync() is not { } name)
        {
            return;
        }

        var list = Compose(name);
        if (await PersistAsync(() => _session.PutAsCurrentAsync(list)))
        {
            await SaveChangesForAsync(list);
        }
    }

    // The new list's name; the box starts with the default name only while no list is current.
    private Task<string?> AskNameAsync() =>
        _dialogs.ShowDialogAsync(new ModListNameViewModel(
            SaveAsPrompt,
            [.. _session.Lists.Select(list => list.Name)],
            _session.Current is null ? ModListNames.Default : string.Empty));

    // Saves the staged load order while the list just saved is remembered as the one being saved.
    private async Task SaveChangesForAsync(ModList list)
    {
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

    // The imported list is stored even when the user then keeps the changes not applied yet (Cancel): it is in the
    // menu, ready to load.
    private async Task ImportAsync()
    {
        if (await _transfer.ImportAsync() is not { } imported)
        {
            return;
        }

        var list = imported with { Name = _composer.UniqueName(imported.Name, _session.Lists) };
        if (await PersistAsync(() => _session.PutAsync(list)) && await ResolveChangesAsync(list.Name))
        {
            await LoadListAsync(list);
        }
    }

    private Task ExportAsync()
    {
        var name = CurrentName;
        return _transfer.ExportAsync(name, () => Compose(name));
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
}