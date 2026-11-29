using QMM.App.Operations.ViewModels;
using QMM.App.Shell.Abstractions;
using QMM.App.Shell.Services;
using QMM.App.Shell.ViewModels;
using QMM.App.Threading.Abstractions;
using QMM.Core.Logging.Services;
using QMM.Tests.Common.Lifetime.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Threading.Services;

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
    /// The Settings window opened by the banner's "Open settings". Records the calls.
    /// </summary>
    public RecordingSettingsWindowOpener SettingsWindow { get; } = new();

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
            new FileMenuViewModel(Lifetime),
            new ModsMenuViewModel(Markers),
            new GameMenuViewModel(Markers),
            new HelpMenuViewModel(),
            new SetupBannerViewModel(SettingsWindow),
            new StatusBarViewModel(notes),
            new LogPaneViewModel(LogFeed, Dispatcher));
    }
}