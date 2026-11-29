using QMM.App.Operations.ViewModels;
using QMM.App.Shell.Abstractions;
using QMM.App.Shell.Services;
using QMM.App.Shell.ViewModels;
using QMM.App.Threading.Abstractions;
using QMM.Core.Logging.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Game.Services;
using QMM.Tests.Common.Lifetime.Services;
using QMM.Tests.Common.Logging.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Setup.Services;
using QMM.Tests.Common.Threading.Services;
using QMM.Tests.Common.Versioning.Services;

namespace QMM.Tests.Common.Shell.Services;

/// <summary>
/// Builds a <see cref="MainWindowViewModel" /> with a real log feed, status notes and markers and no other services.
/// </summary>
public sealed class MainWindowViewModelBuilder
{
    /// <summary>
    /// The lifetime the File → Exit command shuts down. Records the call.
    /// </summary>
    public RecordingLifetime Lifetime { get; } = new();

    /// <summary>
    /// The feed shown by the log pane.
    /// </summary>
    public LogFeed LogFeed { get; } = new();

    /// <summary>
    /// The ⚠ markers shown by the Mods and Game menus. All hidden until a test updates them.
    /// </summary>
    public OperationMarkersViewModel Markers { get; } = new();

    /// <summary>
    /// The Settings window opened by the banner's "Open settings" and File → Settings. Records the calls.
    /// </summary>
    public RecordingSettingsWindowOpener SettingsWindow { get; } = new();

    /// <summary>
    /// The first-run wizard opened by File → Run first-run wizard. Records the calls.
    /// </summary>
    public RecordingWizardOpener Wizard { get; } = new();

    /// <summary>
    /// The actions run by the Game menu. Records the calls.
    /// </summary>
    public RecordingGameActions Game { get; } = new();

    /// <summary>
    /// The dialogs shown by the Help menu.
    /// </summary>
    public RecordingDialogService Dialogs { get; } = new();

    /// <summary>
    /// The folders opened by the Help menu.
    /// </summary>
    public RecordingFolderOpener Folders { get; } = new();

    /// <summary>
    /// The log session whose folder Help → Open log folder opens.
    /// </summary>
    public FakeLogSession LogSession { get; } = new();

    /// <summary>
    /// The URLs opened from the About dialog.
    /// </summary>
    public RecordingShellLauncher Shell { get; } = new();

    /// <summary>
    /// The dispatcher used by the log pane and the status notes. Defaults to running work at once.
    /// </summary>
    public IUiDispatcher Dispatcher { get; init; } = new ImmediateUiDispatcher();

    /// <summary>
    /// Builds the view model. Each call creates new notes, banner and log pane.
    /// </summary>
    public MainWindowViewModel Build()
    {
        IStatusNotes notes = new StatusNotes(Dispatcher);
        return new MainWindowViewModel(
            new FileMenuViewModel(Lifetime, SettingsWindow, Wizard),
            new ModsMenuViewModel(Markers),
            new GameMenuViewModel(Markers, Game),
            new HelpMenuViewModel(LogSession, Folders, Dialogs, new FixedVersionProvider(), Shell),
            new SetupBannerViewModel(SettingsWindow),
            new StatusBarViewModel(notes),
            new LogPaneViewModel(LogFeed, Dispatcher));
    }
}