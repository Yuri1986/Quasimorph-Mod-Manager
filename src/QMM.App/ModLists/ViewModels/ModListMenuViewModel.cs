using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.ModLists.Abstractions;
using QMM.App.Shell.Abstractions;

namespace QMM.App.ModLists.ViewModels;

/// <summary>
/// The top bar's Mod list ▾ (spec "Mod lists"): the current list's name, the saved lists to load, Save current as new
/// list..., New empty list..., Copy, Rename... and Delete... of the current list, Import from file... and Export to
/// file.... Apply to game in the status bar also writes the current list. The commands run the workflows of
/// <see cref="IModListSwitchWorkflow" />; this view model keeps the menu items and when each command is available.
/// </summary>
public sealed partial class ModListMenuViewModel : ObservableObject, IDisposable
{
    private readonly IModListSession _session;
    private readonly IModListSwitchWorkflow _workflow;
    private readonly IStatusNotes _notes;

    public ModListMenuViewModel(IModListSession session, IModListSwitchWorkflow workflow, IStatusNotes notes)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(workflow);
        ArgumentNullException.ThrowIfNull(notes);
        _session = session;
        _workflow = workflow;
        _notes = notes;

        LoadListCommand = new AsyncRelayCommand<ModListItemViewModel>(item => item is null ? Task.CompletedTask : _workflow.LoadAsync(item.Name));
        SaveAsCommand = new AsyncRelayCommand(_workflow.SaveAsNewAsync);
        ImportCommand = new AsyncRelayCommand(_workflow.ImportAsync);
        ExportCommand = new AsyncRelayCommand(_workflow.ExportAsync);
        NewCommand = new AsyncRelayCommand(_workflow.NewEmptyAsync);
        CopyCommand = new AsyncRelayCommand(_workflow.CopyCurrentAsync, () => _workflow.HasCurrentList);
        RenameCommand = new AsyncRelayCommand(_workflow.RenameCurrentAsync, () => _workflow.CanChangeCurrentList);
        DeleteCommand = new AsyncRelayCommand(_workflow.DeleteCurrentAsync, () => _workflow.CanChangeCurrentList);
        _session.Changed += OnSessionChanged;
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
    public string CurrentName => _workflow.CurrentName;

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
}