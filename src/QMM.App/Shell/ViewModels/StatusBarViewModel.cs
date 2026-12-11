using System.Collections.ObjectModel;
using System.Globalization;

using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Game.Abstractions;
using QMM.App.Library.ViewModels;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.Operations.ViewModels;
using QMM.App.Queue.ViewModels;
using QMM.App.Shell.Abstractions;
using QMM.App.Shell.Models;
using QMM.Core.Operations.Models;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The status bar at the bottom of the main window: problem notes, the current mod update step, the Log button, and
/// Refresh, Discard changes, Apply to game and Launch game.
/// </summary>
public sealed class StatusBarViewModel
{
    /// <summary>
    /// The launch prompt's buttons.
    /// </summary>
    public const string SaveAndLaunch = "Apply and launch";

    /// <summary>
    /// The launch prompt's button that launches with the applied load order.
    /// </summary>
    public const string LaunchWithoutSaving = "Launch without applying";

    private const string Cancel = "Cancel";

    private readonly IGameActions _game;
    private readonly IDialogService _dialogs;

    public StatusBarViewModel(
        IStatusNotes notes,
        ModUpdatesViewModel modUpdates,
        LibraryViewModel library,
        IGameActions game,
        IDialogService dialogs,
        LogPaneViewModel logPane,
        DownloadQueueViewModel queue,
        OperationMarkersViewModel markers)
    {
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(modUpdates);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logPane);
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(markers);
        _game = game;
        _dialogs = dialogs;
        Notes = notes.Notes;
        ModUpdates = modUpdates;
        Library = library;
        LogPane = logPane;
        Queue = queue;
        LaunchGameMarker = markers[Operation.Launch];
        LaunchGameCommand = new AsyncRelayCommand(LaunchGameAsync);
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
    /// The log drawer, which the Log button opens and closes and whose warning count it shows.
    /// </summary>
    public LogPaneViewModel LogPane { get; }

    /// <summary>
    /// The download strip, for the Downloads button (shown while downloading; hides or shows the strip).
    /// </summary>
    public DownloadQueueViewModel Queue { get; }

    /// <summary>
    /// The marker of <see cref="LaunchGameCommand" />: its tooltip says why the Launch operation's settings are invalid.
    /// </summary>
    public OperationMarkerViewModel LaunchGameMarker { get; }

    /// <summary>
    /// Launch game. With changes not applied yet it first asks whether to apply them.
    /// </summary>
    public IAsyncRelayCommand LaunchGameCommand { get; }

    private async Task LaunchGameAsync()
    {
        if (Library.HasChanges)
        {
            var count = Library.ChangeCount;
            var choice = await _dialogs.ChooseAsync(
                DialogKind.Question,
                "Apply changes before launching?",
                string.Create(
                    CultureInfo.CurrentCulture,
                    $"The Active list has {count} {(count == 1 ? "change" : "changes")} that the game won't see unless you apply them."),
                [
                    new DialogChoice<LaunchPromptChoice>(SaveAndLaunch, LaunchPromptChoice.SaveAndLaunch),
                    new DialogChoice<LaunchPromptChoice>(LaunchWithoutSaving, LaunchPromptChoice.LaunchWithoutSaving),
                    new DialogChoice<LaunchPromptChoice>(Cancel, LaunchPromptChoice.Cancel),
                ]);
            if (choice == LaunchPromptChoice.Cancel
                || (choice == LaunchPromptChoice.SaveAndLaunch && !await Library.SaveChangesAsync()))
            {
                return;
            }
        }

        await _game.LaunchGameAsync();
    }
}