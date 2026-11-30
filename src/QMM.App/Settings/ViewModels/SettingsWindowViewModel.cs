using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Game.Abstractions;
using QMM.App.GitHub.ViewModels;
using QMM.App.Settings.Models;
using QMM.App.Settings.Services;
using QMM.App.SteamCmd.ViewModels;

namespace QMM.App.Settings.ViewModels;

/// <summary>
/// The Settings window: every setting with live validation, Save and Cancel, "Run first-run wizard", "Download
/// SteamCMD", the GitHub token, and the Game actions (which use the saved settings).
/// </summary>
public sealed class SettingsWindowViewModel : SettingsFormViewModel<SettingsWindowResult>
{
    private readonly AsyncRelayCommand _saveCommand;
    private readonly AsyncRelayCommand _runWizardCommand;

    /// <summary>
    /// Creates the window's view model from the effective settings.
    /// </summary>
    public SettingsWindowViewModel(
        SettingsFormServices services,
        IGameActions game,
        GitHubTokenViewModel gitHubToken,
        SteamCmdDownloadViewModel steamCmdDownload,
        ILogger<SettingsWindowViewModel> logger)
        : base(services?.Editors.CreateAll() ?? throw new ArgumentNullException(nameof(services)), services, logger)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(gitHubToken);
        ArgumentNullException.ThrowIfNull(steamCmdDownload);

        SteamCmdDownload = steamCmdDownload;
        AttachSteamCmdDownload(steamCmdDownload);

        GitHubToken = gitHubToken;
        _saveCommand = new AsyncRelayCommand(() => SaveAndCloseAsync(SettingsWindowResult.Saved), () => CanSave);
        _runWizardCommand = new AsyncRelayCommand(
            () => SaveAndCloseAsync(SettingsWindowResult.RunWizard),
            () => CanSave);
        CancelCommand = new RelayCommand(() => Close(SettingsWindowResult.Closed));
        LaunchGameCommand = new AsyncRelayCommand(game.LaunchGameAsync);
        OpenModsFolderCommand = new AsyncRelayCommand(game.OpenModsFolderAsync);
        OpenGameDataFolderCommand = new AsyncRelayCommand(game.OpenGameDataFolderAsync);
    }

    /// <inheritdoc />
    public override string Title => "Settings";

    /// <summary>
    /// The GitHub token row: kept in protected storage, shown only as "Set" or "Not set".
    /// </summary>
    public GitHubTokenViewModel GitHubToken { get; }

    /// <summary>
    /// "Set" or "Not set".
    /// </summary>
    public string GitHubTokenStatus => GitHubToken.Status;

    /// <summary>
    /// "Download SteamCMD" into the folder in the SteamCMD box.
    /// </summary>
    public SteamCmdDownloadViewModel SteamCmdDownload { get; }

    /// <summary>
    /// Saves the changes and closes the window.
    /// </summary>
    public ICommand SaveCommand => _saveCommand;

    /// <summary>
    /// Closes the window without saving.
    /// </summary>
    public ICommand CancelCommand { get; }

    /// <summary>
    /// Saves the changes, closes the window and opens the first-run wizard.
    /// </summary>
    public ICommand RunFirstRunWizardCommand => _runWizardCommand;

    /// <summary>
    /// Launches the game with the saved settings.
    /// </summary>
    public ICommand LaunchGameCommand { get; }

    /// <summary>
    /// Opens the saved mods folder.
    /// </summary>
    public ICommand OpenModsFolderCommand { get; }

    /// <summary>
    /// Opens the saved game data folder.
    /// </summary>
    public ICommand OpenGameDataFolderCommand { get; }

    /// <inheritdoc />
    protected override void OnRevalidated()
    {
        _saveCommand?.NotifyCanExecuteChanged();
        _runWizardCommand?.NotifyCanExecuteChanged();
    }

    private async Task SaveAndCloseAsync(SettingsWindowResult result)
    {
        if (await SaveAsync(_ => true))
        {
            Close(result);
        }
    }
}