using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Options;

using QMM.App.DesktopIntegration.ViewModels;
using QMM.App.Settings.Abstractions;
using QMM.App.Settings.Models;
using QMM.App.Settings.ViewModels;
using QMM.App.Setup.Models;
using QMM.App.SteamCmd.ViewModels;
using QMM.App.Theme.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.SteamCmd.Models;

namespace QMM.App.Setup.ViewModels;

/// <summary>
/// The first-run wizard, in five steps: Welcome, Find your game (game, mods and game data folders with ✓/⚠/✗, pickers,
/// "Detect again" and "Create folder"), Get SteamCMD, Pick a look (theme and accent, previewed at once) and Ready (a
/// summary with Fix links and, on Linux, the application-menu and desktop-shortcut switches). "Finish" needs the first
/// three folders valid; both "Finish" and "Skip for now" save every valid value and apply the switches. Its result is <see langword="true" /> after "Finish".
/// </summary>
public sealed class FirstRunWizardViewModel : SettingsFormViewModel<bool>
{
    private readonly IAppearanceSync _appearance;
    private readonly AsyncRelayCommand _finishCommand;
    private readonly RelayCommand _backCommand;
    private readonly RelayCommand _nextCommand;

    /// <summary>
    /// Creates the wizard from the effective settings. Call <see cref="DetectAsync" /> before showing it.
    /// </summary>
    public FirstRunWizardViewModel(
        ISettingEditorFactory editors,
        IOptionsMonitor<QmmSettings> settings,
        ISettingsDraftValidator validator,
        ISettingsFormSaver saver,
        IFormFolderCreator folderCreator,
        IDebouncer debouncer,
        SteamCmdDownloadViewModel steamCmdDownload,
        DesktopIntegrationViewModel desktopIntegration,
        IAppearanceSync appearance,
        SteamCmdPlatform steamCmdPlatform)
        : base(
            editors?.CreateWizardEditors() ?? throw new ArgumentNullException(nameof(editors)),
            settings,
            validator,
            saver,
            folderCreator,
            debouncer)
    {
        ArgumentNullException.ThrowIfNull(steamCmdDownload);
        ArgumentNullException.ThrowIfNull(appearance);
        ArgumentNullException.ThrowIfNull(desktopIntegration);
        ArgumentNullException.ThrowIfNull(steamCmdPlatform);
        DesktopIntegration = desktopIntegration;
        SteamCmdLibraryHint = steamCmdPlatform.MissingLibraryHint;
        _appearance = appearance;
        SteamCmdDownload = steamCmdDownload;
        AttachSteamCmdDownload(steamCmdDownload);
        _finishCommand = new AsyncRelayCommand(() => SaveAndCloseAsync(true), () => CanFinish);
        SkipCommand = new AsyncRelayCommand(() => SaveAndCloseAsync(false));
        _backCommand = new RelayCommand(() => GoTo(CurrentStep - 1), () => CurrentStep > WizardStep.Welcome);
        _nextCommand = new RelayCommand(() => GoTo(CurrentStep + 1), () => CurrentStep < WizardStep.Ready);
        Steps =
        [
            new WizardStepViewModel(WizardStep.Welcome, "Welcome"),
            new WizardStepViewModel(WizardStep.Game, "Find your game"),
            new WizardStepViewModel(WizardStep.SteamCmd, "Get SteamCMD"),
            new WizardStepViewModel(WizardStep.Look, "Pick a look"),
            new WizardStepViewModel(WizardStep.Ready, "Ready"),
        ];
        Accent.ValueChanged += OnLookChanged;
        Theme.ValueChanged += OnLookChanged;
        Revalidate();
    }

    /// <inheritdoc />
    public override string Title => "Set up QMM";

    /// <summary>
    /// The steps, for the list on the left.
    /// </summary>
    public IReadOnlyList<WizardStepViewModel> Steps { get; }

    /// <summary>
    /// The step shown now.
    /// </summary>
    public WizardStep CurrentStep { get; private set; }

    /// <summary>
    /// Whether the Welcome step is shown.
    /// </summary>
    public bool IsWelcomeStep => CurrentStep == WizardStep.Welcome;

    /// <summary>
    /// Whether the Find your game step is shown.
    /// </summary>
    public bool IsGameStep => CurrentStep == WizardStep.Game;

    /// <summary>
    /// Whether the Get SteamCMD step is shown.
    /// </summary>
    public bool IsSteamCmdStep => CurrentStep == WizardStep.SteamCmd;

    /// <summary>
    /// Whether the Pick a look step is shown.
    /// </summary>
    public bool IsLookStep => CurrentStep == WizardStep.Look;

    /// <summary>
    /// Whether the Ready step is shown, with Finish in place of Next.
    /// </summary>
    public bool IsReadyStep => CurrentStep == WizardStep.Ready;

    /// <summary>
    /// The game folder.
    /// </summary>
    public FolderSettingViewModel GameFolder => EditorSet.GameFolder;

    /// <summary>
    /// The mods folder (empty: derived from the game folder).
    /// </summary>
    public FolderSettingViewModel ModsFolder => EditorSet.ModsFolder;

    /// <summary>
    /// The game data folder.
    /// </summary>
    public FolderSettingViewModel GameDataFolder => EditorSet.GameDataFolder;

    /// <summary>
    /// The SteamCMD folder.
    /// </summary>
    public FolderSettingViewModel SteamCmdFolder => EditorSet.SteamCmdFolder;

    /// <summary>
    /// The accent colour.
    /// </summary>
    public ChoiceSettingViewModel Accent => EditorSet.Accent;

    /// <summary>
    /// The theme.
    /// </summary>
    public ChoiceSettingViewModel Theme => EditorSet.Theme;

    /// <summary>
    /// "Download SteamCMD" into the SteamCMD folder.
    /// </summary>
    public SteamCmdDownloadViewModel SteamCmdDownload { get; }

    /// <summary>
    /// The Ready step's application-menu and desktop-shortcut switches (Linux only).
    /// </summary>
    public DesktopIntegrationViewModel DesktopIntegration { get; }

    /// <summary>
    /// Whether the game, mods and game data folders are valid, so "Finish" is enabled.
    /// </summary>
    public bool CanFinish => GameFolder.IsValid && ModsFolder.IsValid && GameDataFolder.IsValid;

    /// <summary>
    /// Whether the SteamCMD folder holds SteamCMD.
    /// </summary>
    public bool IsSteamCmdReady => SteamCmdFolder.IsValid;

    /// <summary>
    /// The Ready step's lines.
    /// </summary>
    public IReadOnlyList<WizardSummaryRowViewModel> Summary { get; private set; } = [];

    /// <summary>
    /// The Ready step's heading.
    /// </summary>
    public string ReadyTitle => CanFinish && IsSteamCmdReady ? "All set" : "Almost there";

    /// <summary>
    /// The text under the Ready step's lines.
    /// </summary>
    public string ReadyText => CanFinish
        ? "Finish saves these settings and opens your mod list."
        : "Finish needs the game folder, the mods folder and the game data folder. Skip for now saves what is valid and opens QMM with the missing settings marked.";

    /// <summary>
    /// The SteamCMD step's heading line.
    /// </summary>
    public string SteamCmdTitle => IsSteamCmdReady ? "SteamCMD is ready" : "SteamCMD isn’t downloaded yet";

    /// <summary>
    /// The SteamCMD step's note on the system libraries SteamCMD needs on this OS (the 32-bit libraries on Linux), the
    /// same hint a failed start shows; <see langword="null" /> when the OS has none.
    /// </summary>
    public string? SteamCmdLibraryHint { get; }

    /// <summary>
    /// "Start" on the Welcome step, "Next" after it.
    /// </summary>
    public string NextText => IsWelcomeStep ? "Start" : "Next";

    /// <summary>
    /// Goes to the previous step.
    /// </summary>
    public ICommand BackCommand => _backCommand;

    /// <summary>
    /// Goes to the next step.
    /// </summary>
    public ICommand NextCommand => _nextCommand;

    /// <summary>
    /// Saves every valid value and closes the wizard.
    /// </summary>
    public ICommand FinishCommand => _finishCommand;

    /// <summary>
    /// "Skip for now": saves every valid value and closes the wizard.
    /// </summary>
    public ICommand SkipCommand { get; }

    /// <summary>
    /// Reads which desktop entries exist and proposes the defaults for them, then runs the game and game data detectors
    /// and fills the empty boxes with what they find.
    /// </summary>
    public async Task DetectAsync(CancellationToken cancellationToken = default)
    {
        await DesktopIntegration.LoadAsync(cancellationToken);
        DesktopIntegration.ProposeDefaults();
        await Task.WhenAll(
            GameFolder.DetectAsync(DetectMode.FillEmpty, cancellationToken),
            GameDataFolder.DetectAsync(DetectMode.FillEmpty, cancellationToken));
    }

    /// <summary>
    /// Shows <paramref name="step" />.
    /// </summary>
    public void GoTo(WizardStep step)
    {
        if (step is < WizardStep.Welcome or > WizardStep.Ready || step == CurrentStep)
        {
            return;
        }

        // The step marks and the summary show validation results: bring them up to date first.
        FlushValidation();

        CurrentStep = step;
        OnPropertyChanged(nameof(CurrentStep));
        OnPropertyChanged(nameof(IsWelcomeStep));
        OnPropertyChanged(nameof(IsGameStep));
        OnPropertyChanged(nameof(IsSteamCmdStep));
        OnPropertyChanged(nameof(IsLookStep));
        OnPropertyChanged(nameof(IsReadyStep));
        OnPropertyChanged(nameof(NextText));
        _backCommand.NotifyCanExecuteChanged();
        _nextCommand.NotifyCanExecuteChanged();
        Refresh();
    }

    /// <inheritdoc />
    protected override void OnRevalidated()
    {
        OnPropertyChanged(nameof(CanFinish));
        _finishCommand.NotifyCanExecuteChanged();
        Refresh();
    }

    private void Refresh()
    {
        foreach (var step in Steps)
        {
            step.Update(CurrentStep, step.Step switch
            {
                WizardStep.Game => CanFinish,
                WizardStep.SteamCmd => IsSteamCmdReady,
                _ => true,
            });
        }

        Summary =
        [
            FolderRow("GameFolder", "Game folder", GameFolder),
            FolderRow("ModsFolder", "Mods folder", ModsFolder),
            FolderRow("GameDataFolder", "Game data folder", GameDataFolder),
            new WizardSummaryRowViewModel(
                "SteamCmd",
                "SteamCMD",
                IsSteamCmdReady ? "Ready" : "Not downloaded: Workshop mods won’t download",
                IsSteamCmdReady ? WizardSummaryState.Ok : WizardSummaryState.Warning,
                () => GoTo(WizardStep.SteamCmd)),
            new WizardSummaryRowViewModel(
                "Look",
                "Look",
                $"{Theme.SelectedOption?.Label} theme, {Accent.SelectedOption?.Label.ToLowerInvariant()} accent",
                WizardSummaryState.Ok,
                () => GoTo(WizardStep.Look)),
        ];
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(IsSteamCmdReady));
        OnPropertyChanged(nameof(SteamCmdTitle));
        OnPropertyChanged(nameof(ReadyTitle));
        OnPropertyChanged(nameof(ReadyText));
    }

    // A required folder of the Game step.
    private WizardSummaryRowViewModel FolderRow(string id, string label, FolderSettingViewModel folder)
    {
        var value = string.IsNullOrWhiteSpace(folder.Text)
            ? folder.IsValid ? "Inside the game folder" : "Not set"
            : folder.Text;
        return new WizardSummaryRowViewModel(id, label, value, folder.IsValid ? WizardSummaryState.Ok : WizardSummaryState.Invalid,
            () => GoTo(WizardStep.Game));
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Accent.ValueChanged -= OnLookChanged;
            Theme.ValueChanged -= OnLookChanged;
        }

        base.Dispose(disposing);
    }

    private void OnLookChanged(object? sender, EventArgs e) => PreviewLook();

    private void PreviewLook()
    {
        if (Enum.TryParse<ThemeSetting>(Theme.SelectedOption?.Value, out var theme)
            && Enum.TryParse<AccentSetting>(Accent.SelectedOption?.Value, out var accent))
        {
            _appearance.Preview(theme, accent);
        }
    }

    private async Task SaveAndCloseAsync(bool finished)
    {
        // "Finish" may have been enabled by a result still waiting for typing to pause.
        FlushValidation();
        if (finished && !CanFinish)
        {
            return;
        }

        if (await SaveAsync(editor => editor.IsValid))
        {
            // A failed switch has been reported; the settings are saved, so the wizard still closes.
            await DesktopIntegration.ApplyAsync();
            Close(finished);
        }
    }
}