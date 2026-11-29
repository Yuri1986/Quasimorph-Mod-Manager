using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Library.Services;
using QMM.App.Library.ViewModels;
using QMM.App.Operations.ViewModels;
using QMM.App.Shell.Abstractions;
using QMM.App.Shell.Services;
using QMM.App.Shell.ViewModels;
using QMM.App.Threading.Abstractions;
using QMM.Core.Library.Services;
using QMM.Core.Logging.Services;
using QMM.Core.Operations.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Lifetime.Services;
using QMM.Tests.Common.Operations.Services;
using QMM.Tests.Common.Removal.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Common.Shell.Services;

/// <summary>
/// Builds a <see cref="MainWindowViewModel" /> with a real log feed, status notes and markers, and fakes for
/// the library's services.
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
    /// The library loader. Returns an empty library until a test sets its snapshot.
    /// </summary>
    public FakeLibraryLoader LibraryLoader { get; } = new();

    /// <summary>
    /// The operation guard used by the library's commands. Proceeds unless a test says otherwise.
    /// </summary>
    public ScriptedOperationGuard Guard { get; } = new();

    /// <summary>
    /// The preflight used by the startup scan. Every setting is valid unless a test says otherwise.
    /// </summary>
    public ScriptedOperationPreflight Preflight { get; } = new();

    /// <summary>
    /// The removal workflow behind "keep one". Records the calls.
    /// </summary>
    public RecordingModRemovalWorkflow Removal { get; } = new();

    /// <summary>
    /// The dialogs shown by the library. Records the calls.
    /// </summary>
    public RecordingDialogService Dialogs { get; } = new();

    /// <summary>
    /// The file system thumbnails are read from.
    /// </summary>
    public FakeFileSystem FileSystem { get; } = new();

    /// <summary>
    /// Builds the library view model alone, over the same fakes as <see cref="Build" />.
    /// </summary>
    public LibraryViewModel BuildLibrary() =>
        new(
            LibraryLoader,
            new ModStatusResolver(),
            new ModDisplayFormatter(new ModSourceDetector()),
            new ThumbnailLoader(FileSystem, NullLogger<ThumbnailLoader>.Instance),
            Guard,
            Preflight,
            new OperationTracker(),
            Removal,
            Dialogs,
            NullLogger<LibraryViewModel>.Instance);

    /// <summary>
    /// Builds the view model. Each call creates new notes, banner, log pane and library.
    /// </summary>
    public MainWindowViewModel Build()
    {
        IStatusNotes notes = new StatusNotes(Dispatcher);
        var library = BuildLibrary();
        return new MainWindowViewModel(
            new FileMenuViewModel(Lifetime),
            new ModsMenuViewModel(Markers, library),
            new GameMenuViewModel(Markers),
            new HelpMenuViewModel(),
            new SetupBannerViewModel(SettingsWindow),
            new StatusBarViewModel(notes),
            new LogPaneViewModel(LogFeed, Dispatcher),
            library);
    }
}