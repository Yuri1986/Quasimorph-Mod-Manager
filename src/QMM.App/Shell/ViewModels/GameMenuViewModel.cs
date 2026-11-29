using System.Windows.Input;

using QMM.App.Operations.ViewModels;
using QMM.App.Shell.Models;
using QMM.Core.Operations.Models;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The Game menu's commands, and the ⚠ marker of each item that runs a guarded operation.
/// </summary>
public sealed class GameMenuViewModel(OperationMarkersViewModel markers)
{
    /// <summary>
    /// Game → Launch game.
    /// </summary>
    public ICommand LaunchGameCommand { get; } = new UnavailableCommand("F08");

    /// <summary>
    /// Game → Open mods folder.
    /// </summary>
    public ICommand OpenModsFolderCommand { get; } = new UnavailableCommand("F08");

    /// <summary>
    /// Game → Open game data folder.
    /// </summary>
    public ICommand OpenGameDataFolderCommand { get; } = new UnavailableCommand("F08");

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