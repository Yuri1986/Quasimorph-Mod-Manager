using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Settings.Services;
using QMM.App.Settings.ViewModels;
using QMM.App.SteamCmd.ViewModels;
using QMM.Core.Settings.Models;

namespace QMM.App.Setup.ViewModels;

/// <summary>
/// The first-run wizard: detected values for the game, mods, game data and SteamCMD folders with ✓/⚠/✗, pickers and
/// "Detect again", and "Download SteamCMD". "Finish" needs the first three valid; both "Finish" and "Skip for now" save every valid value. Its
/// result is <see langword="true" /> after "Finish".
/// </summary>
public sealed class FirstRunWizardViewModel : SettingsFormViewModel<bool>
{
    private readonly AsyncRelayCommand _finishCommand;

    /// <summary>
    /// Creates the wizard from the effective settings. Call <see cref="DetectAsync" /> before showing it.
    /// </summary>
    public FirstRunWizardViewModel(
        SettingsFormServices services,
        SteamCmdDownloadViewModel steamCmdDownload,
        ILogger<FirstRunWizardViewModel> logger)
        : base(
            services?.Editors.CreateWizardEditors() ?? throw new ArgumentNullException(nameof(services)),
            services,
            logger)
    {
        ArgumentNullException.ThrowIfNull(steamCmdDownload);
        SteamCmdDownload = steamCmdDownload;
        AttachSteamCmdDownload(steamCmdDownload);
        _finishCommand = new AsyncRelayCommand(() => SaveAndCloseAsync(true), () => CanFinish);
        SkipCommand = new AsyncRelayCommand(() => SaveAndCloseAsync(false));
    }

    /// <inheritdoc />
    public override string Title => "Set up QMM";

    /// <summary>
    /// The game folder.
    /// </summary>
    public FolderSettingViewModel GameFolder => Folder(SettingKey.GameFolder);

    /// <summary>
    /// The mods folder (empty: derived from the game folder).
    /// </summary>
    public FolderSettingViewModel ModsFolder => Folder(SettingKey.ModsFolder);

    /// <summary>
    /// The game data folder.
    /// </summary>
    public FolderSettingViewModel GameDataFolder => Folder(SettingKey.GameDataFolder);

    /// <summary>
    /// The SteamCMD folder.
    /// </summary>
    public FolderSettingViewModel SteamCmdFolder => Folder(SettingKey.SteamCmdFolder);

    /// <summary>
    /// "Download SteamCMD" into the SteamCMD folder.
    /// </summary>
    public SteamCmdDownloadViewModel SteamCmdDownload { get; }

    /// <summary>
    /// Whether the game, mods and game data folders are valid, so "Finish" is enabled.
    /// </summary>
    public bool CanFinish => GameFolder.IsValid && ModsFolder.IsValid && GameDataFolder.IsValid;

    /// <summary>
    /// Saves every valid value and closes the wizard.
    /// </summary>
    public ICommand FinishCommand => _finishCommand;

    /// <summary>
    /// "Skip for now": saves every valid value and closes the wizard.
    /// </summary>
    public ICommand SkipCommand { get; }

    /// <summary>
    /// Runs the game and game data detectors and fills the empty boxes with what they find.
    /// </summary>
    public Task DetectAsync(CancellationToken cancellationToken = default) =>
        Task.WhenAll(
            GameFolder.DetectAsync(overwrite: false, cancellationToken),
            GameDataFolder.DetectAsync(overwrite: false, cancellationToken));

    /// <inheritdoc />
    protected override void OnRevalidated()
    {
        OnPropertyChanged(nameof(CanFinish));
        _finishCommand?.NotifyCanExecuteChanged();
    }

    private FolderSettingViewModel Folder(SettingKey key) => (FolderSettingViewModel)Editor(key);

    private async Task SaveAndCloseAsync(bool finished)
    {
        if (await SaveAsync(editor => editor.IsValid))
        {
            Close(finished);
        }
    }
}