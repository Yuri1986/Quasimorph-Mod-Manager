using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using QMM.App.Game.Abstractions;
using QMM.App.Operations.ViewModels;
using QMM.Core.Operations.Models;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The Game menu's commands, and the ⚠ marker of each item that runs a guarded operation.
/// </summary>
public sealed class GameMenuViewModel
{
    public GameMenuViewModel(OperationMarkersViewModel markers, IGameActions game)
    {
        ArgumentNullException.ThrowIfNull(markers);
        ArgumentNullException.ThrowIfNull(game);
        OpenModsFolderCommand = new AsyncRelayCommand(game.OpenModsFolderAsync);
        OpenGameDataFolderCommand = new AsyncRelayCommand(game.OpenGameDataFolderAsync);
        OpenModsFolderMarker = markers[Operation.OpenModsFolder];
        OpenGameDataFolderMarker = markers[Operation.OpenGameDataFolder];
    }

    /// <summary>
    /// Game → Open mods folder.
    /// </summary>
    public ICommand OpenModsFolderCommand { get; }

    /// <summary>
    /// Game → Open game data folder.
    /// </summary>
    public ICommand OpenGameDataFolderCommand { get; }

    /// <summary>
    /// The marker of <see cref="OpenModsFolderCommand" />.
    /// </summary>
    public OperationMarkerViewModel OpenModsFolderMarker { get; }

    /// <summary>
    /// The marker of <see cref="OpenGameDataFolderCommand" />.
    /// </summary>
    public OperationMarkerViewModel OpenGameDataFolderMarker { get; }
}