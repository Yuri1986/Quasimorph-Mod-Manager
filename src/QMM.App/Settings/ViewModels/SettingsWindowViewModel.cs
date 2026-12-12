using System.ComponentModel;
using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Options;

using QMM.App.DesktopIntegration.ViewModels;
using QMM.App.GitHub.ViewModels;
using QMM.App.Settings.Abstractions;
using QMM.App.Settings.Models;
using QMM.App.SteamCmd.ViewModels;
using QMM.App.Threading.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.ViewModels;

/// <summary>
/// The Settings window: sections Game, Downloads, Updates, Appearance, Desktop (Linux only) and Logging, every setting with live
/// validation (a section with an invalid value gets a dot), "Save (n)" and Cancel, "Run first-run wizard", "Download
/// SteamCMD" and the GitHub token.
/// </summary>
public sealed class SettingsWindowViewModel : SettingsFormViewModel<SettingsWindowResult>
{
    private readonly AsyncRelayCommand _saveCommand;
    private readonly AsyncRelayCommand _runWizardCommand;

    /// <summary>
    /// Creates the window's view model from the effective settings.
    /// </summary>
    public SettingsWindowViewModel(
        ISettingEditorFactory editors,
        IOptionsMonitor<QmmSettings> settings,
        ISettingsDraftValidator validator,
        ISettingsFormSaver saver,
        IFormFolderCreator folderCreator,
        IDebouncer debouncer,
        GitHubTokenViewModel gitHubToken,
        SteamCmdDownloadViewModel steamCmdDownload,
        DesktopIntegrationViewModel desktopIntegration)
        : base(
            editors?.CreateAll() ?? throw new ArgumentNullException(nameof(editors)),
            settings,
            validator,
            saver,
            folderCreator,
            debouncer)
    {
        ArgumentNullException.ThrowIfNull(gitHubToken);
        ArgumentNullException.ThrowIfNull(steamCmdDownload);
        ArgumentNullException.ThrowIfNull(desktopIntegration);

        SteamCmdDownload = steamCmdDownload;
        AttachSteamCmdDownload(steamCmdDownload);

        GitHubToken = gitHubToken;
        DesktopIntegration = desktopIntegration;
        DesktopIntegration.PropertyChanged += OnDesktopIntegrationChanged;
        _saveCommand = new AsyncRelayCommand(() => SaveAndCloseAsync(SettingsWindowResult.Saved), () => CanSave);
        _runWizardCommand = new AsyncRelayCommand(
            () => SaveAndCloseAsync(SettingsWindowResult.RunWizard),
            () => CanSave);
        CancelCommand = new RelayCommand(() => Close(SettingsWindowResult.Closed));
        Sections =
        [
            Section(SettingsSectionId.Game, "Game", "Where Quasimorph and its mods live, and how QMM starts it.",
                SettingKey.GameFolder, SettingKey.ModsFolder, SettingKey.GameDataFolder, SettingKey.LaunchCommand,
                SettingKey.GameProcessNames),
            new SettingsSectionViewModel(
                SettingsSectionId.Downloads,
                nameof(SettingsSectionId.Downloads),
                "Downloads and sources",
                "SteamCMD for Workshop mods, GitHub access and how new mod folders are named.",
                [Editor(SettingKey.SteamCmdFolder)],
                [
                    Editor(SettingKey.SteamCmdBusyRetries),
                    Editor(SettingKey.ModFolderNaming),
                    Editor(SettingKey.WorkshopStartPage),
                ],
                Pick),
            Section(SettingsSectionId.Updates, "Updates", "What QMM checks when it starts.",
                SettingKey.CheckQmmUpdatesOnStartup, SettingKey.CheckModUpdatesOnStartup, SettingKey.QmmUpdateChannel),
            Section(SettingsSectionId.Appearance, "Appearance", "How QMM looks.", SettingKey.Accent, SettingKey.Theme),
            .. DesktopSection(),
            Section(SettingsSectionId.Logging, "Logging", "QMM's own log files, one per start.",
                SettingKey.LogFolder, SettingKey.LogFileSizeLimitBytes, SettingKey.LogRetentionDays, SettingKey.LogLevel),
        ];
        Pick(Sections[0]);
        Revalidate();
    }

    /// <inheritdoc />
    public override string Title => "Settings";

    /// <summary>
    /// The GitHub token row: kept in protected storage, shown only as "Set" or "Not set".
    /// </summary>
    public GitHubTokenViewModel GitHubToken { get; }

    /// <summary>
    /// The Desktop section's application-menu and desktop-shortcut switches (Linux only).
    /// </summary>
    public DesktopIntegrationViewModel DesktopIntegration { get; }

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
    /// The sections, in navigation order.
    /// </summary>
    public IReadOnlyList<SettingsSectionViewModel> Sections { get; }

    /// <summary>
    /// The section shown.
    /// </summary>
    public SettingsSectionViewModel? SelectedSection
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(ShowsDownloadExtras));
                OnPropertyChanged(nameof(ShowsDesktopExtras));
            }
        }
    }

    /// <summary>
    /// Whether the Downloads section is shown, with "Download SteamCMD" and the GitHub token under its settings.
    /// </summary>
    public bool ShowsDownloadExtras => SelectedSection?.Id == SettingsSectionId.Downloads;

    /// <summary>
    /// Whether the Desktop section is shown, with its switches.
    /// </summary>
    public bool ShowsDesktopExtras => SelectedSection?.Id == SettingsSectionId.Desktop;

    /// <summary>
    /// How many values differ from the saved ones.
    /// </summary>
    public int ChangeCount => Editors.Count(editor => editor.IsChanged) + DesktopIntegration.ChangeCount;

    /// <summary>
    /// Whether anything would be saved (editors or desktop switches): the Save button then shows in the accent colour.
    /// </summary>
    public bool HasUnsavedChanges => ChangeCount > 0;

    /// <summary>
    /// The Save button: "Save (n)" with changes, "Save" without, "Fix the marked value" while a value can't be read.
    /// </summary>
    public string SaveText => !CanSave ? "Fix the marked value" : ChangeCount > 0 ? $"Save ({ChangeCount})" : "Save";

    /// <summary>
    /// The footer note: how many changes aren't saved yet, or that only changed values are written.
    /// </summary>
    public string FootNote => ChangeCount switch
    {
        0 => "Only values you change are written to settings.json.",
        1 => "1 change not saved yet",
        var count => $"{count} changes not saved yet",
    };

    /// <inheritdoc />
    protected override void OnRevalidated()
    {
        _saveCommand.NotifyCanExecuteChanged();
        _runWizardCommand.NotifyCanExecuteChanged();
        foreach (var section in Sections)
        {
            section.Refresh();
        }

        OnPropertyChanged(nameof(ChangeCount));
        OnPropertyChanged(nameof(HasUnsavedChanges));
        OnPropertyChanged(nameof(SaveText));
        OnPropertyChanged(nameof(FootNote));
    }

    /// <inheritdoc />
    protected override void OnValuesChanged()
    {
        OnPropertyChanged(nameof(ChangeCount));
        OnPropertyChanged(nameof(HasUnsavedChanges));
        OnPropertyChanged(nameof(SaveText));
        OnPropertyChanged(nameof(FootNote));
    }

    /// <summary>
    /// Reads what the window shows from slow sources (which desktop entries exist). The opener awaits it before showing
    /// the window.
    /// </summary>
    public Task LoadAsync(CancellationToken cancellationToken = default) => DesktopIntegration.LoadAsync(cancellationToken);

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DesktopIntegration.PropertyChanged -= OnDesktopIntegrationChanged;
        }

        base.Dispose(disposing);
    }

    private void OnDesktopIntegrationChanged(object? sender, PropertyChangedEventArgs e) => OnRevalidated();

    private SettingsSectionViewModel[] DesktopSection() => DesktopIntegration.IsAvailable
        ? [new(SettingsSectionId.Desktop, nameof(SettingsSectionId.Desktop), "Desktop integration", "Where QMM appears on your desktop.", [], [], Pick)]
        : [];

    private SettingsSectionViewModel Section(
        SettingsSectionId id,
        string title,
        string description,
        params SettingKey[] keys) =>
        new(id, id.ToString(), title, description, [.. keys.Select(Editor)], [], Pick);

    private void Pick(SettingsSectionViewModel section)
    {
        foreach (var other in Sections)
        {
            other.IsSelected = other == section;
        }

        SelectedSection = section;
    }

    private async Task SaveAndCloseAsync(SettingsWindowResult result)
    {
        // The button may have been enabled by a result still waiting for typing to pause.
        FlushValidation();
        if (!CanSave)
        {
            return;
        }

        if (await SaveAsync(_ => true))
        {
            // The settings are written, so the window closes even when a desktop switch failed: ApplyAsync has shown
            // why, and staying open would offer Cancel for values that are already saved.
            await DesktopIntegration.ApplyAsync();
            Close(result);
        }
    }
}