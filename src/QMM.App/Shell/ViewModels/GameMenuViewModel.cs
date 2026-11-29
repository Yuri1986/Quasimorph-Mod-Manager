using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using QMM.App.Game.Abstractions;
using QMM.App.Operations.ViewModels;
using QMM.Core.Operations.Models;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The Game menu's commands, and the ⚠ marker of each item that runs a guarded operation.
/// </summary>
public sealed class GameMenuViewModel(OperationMarkersViewModel markers, IGameActions game)
{
    /// <summary>
    /// Game → Launch game.
    /// </summary>
    public ICommand LaunchGameCommand { get; } = new AsyncRelayCommand(game.LaunchGameAsync);

    /// <summary>
    /// Game → Open mods folder.
    /// </summary>
    public ICommand OpenModsFolderCommand { get; } = new AsyncRelayCommand(game.OpenModsFolderAsync);

    /// <summary>
    /// Game → Open game data folder.
    /// </summary>
    public ICommand OpenGameDataFolderCommand { get; } = new AsyncRelayCommand(game.OpenGameDataFolderAsync);

    /// <summary>
    /// The marker of <see cref="LaunchGameCommand" />.
    /// </summary>
    public OperationMarkerViewModel LaunchGameMarker { get; } = markers[Operation.Launch];

    /// <summary>
    /// The marker of <see cref="OpenModsFolderCommand" />.
    /// </summary>
    public OperationMarkerViewModel OpenModsFolderMarker { get; } = markers[Operation.OpenModsFolder];

    /// <summary>
    /// The marker of <see cref="OpenGameDataFolderCommand" />.
    /// </summary>
    public OperationMarkerViewModel OpenGameDataFolderMarker { get; } = markers[Operation.OpenGameDataFolder];
}