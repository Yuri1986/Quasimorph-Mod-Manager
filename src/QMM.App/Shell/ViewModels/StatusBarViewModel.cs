using System.Collections.ObjectModel;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Game.Abstractions;
using QMM.App.Library.ViewModels;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.Shell.Abstractions;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The status bar at the bottom of the main window: problem notes, the current mod update step, the Log button, and
/// Refresh, Restore, Save and Launch game.
/// </summary>
public sealed partial class StatusBarViewModel : ObservableObject
{
    /// <summary>
    /// The launch prompt's buttons.
    /// </summary>
    public const string SaveAndLaunch = "Save and launch";

    /// <summary>
    /// The launch prompt's button that launches with the saved load order.
    /// </summary>
    public const string LaunchWithoutSaving = "Launch without saving";

    private const string Cancel = "Cancel";

    private readonly IGameActions _game;
    private readonly IDialogService _dialogs;

    public StatusBarViewModel(
        IStatusNotes notes,
        ModUpdatesViewModel modUpdates,
        LibraryViewModel library,
        IGameActions game,
        IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(notes);
        _game = game;
        _dialogs = dialogs;
        Notes = notes.Notes;
        ModUpdates = modUpdates;
        Library = library;
        LaunchGameCommand = new AsyncRelayCommand(LaunchGameAsync);
        ToggleLogCommand = new RelayCommand(() => IsLogOpen = !IsLogOpen);
    }

    /// <summary>
    /// The notes shown, oldest first.
    /// </summary>
    public ReadOnlyObservableCollection<string> Notes { get; }

    /// <summary>
    /// The mod update commands, whose current step shows on the left.
    /// </summary>
    public ModUpdatesViewModel ModUpdates { get; }

    /// <summary>
    /// The library, for Refresh, Restore and Save.
    /// </summary>
    public LibraryViewModel Library { get; }

    /// <summary>
    /// Whether the log drawer is open.
    /// </summary>
    [ObservableProperty]
    public partial bool IsLogOpen { get; set; }

    /// <summary>
    /// The Log button: opens or closes the log drawer.
    /// </summary>
    public IRelayCommand ToggleLogCommand { get; }

    /// <summary>
    /// Launch game. With unsaved changes it first asks whether to save them.
    /// </summary>
    public IAsyncRelayCommand LaunchGameCommand { get; }

    private async Task LaunchGameAsync()
    {
        if (Library.HasChanges)
        {
            var count = Library.ChangeCount;
            var choice = await _dialogs.ShowDialogAsync(new MessageDialogViewModel(
                DialogKind.Question,
                "Save changes before launching?",
                string.Create(
                    CultureInfo.CurrentCulture,
                    $"The Active list has {count} {(count == 1 ? "change" : "changes")} that the game won't see unless you save."),
                [SaveAndLaunch, LaunchWithoutSaving, Cancel]));
            if (choice == SaveAndLaunch)
            {
                if (!await Library.SaveChangesAsync())
                {
                    return;
                }
            }
            else if (choice != LaunchWithoutSaving)
            {
                return;
            }
        }

        await _game.LaunchGameAsync();
    }
}