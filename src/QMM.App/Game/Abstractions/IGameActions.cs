namespace QMM.App.Game.Abstractions;

/// <summary>
/// The Game menu's actions, also offered by the Settings window. Each goes through the operation guard and explains a
/// failure in an error dialog.
/// </summary>
public interface IGameActions
{
    /// <summary>
    /// Game → Launch game.
    /// </summary>
    Task LaunchGameAsync();

    /// <summary>
    /// Game → Open mods folder.
    /// </summary>
    Task OpenModsFolderAsync();

    /// <summary>
    /// Game → Open game data folder.
    /// </summary>
    Task OpenGameDataFolderAsync();
}