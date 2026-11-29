using System.Windows.Input;

using QMM.App.Shell.Models;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The Game menu's commands.
/// </summary>
public sealed class GameMenuViewModel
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
}