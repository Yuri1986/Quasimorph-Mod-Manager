using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using QMM.App.Dialogs.Services;
using QMM.App.Import.ViewModels;
using QMM.App.Library.Abstractions;
using QMM.App.Library.Services;
using QMM.App.Library.ViewModels;
using QMM.App.ModLists.Abstractions;
using QMM.App.ModLists.Services;
using QMM.App.ModLists.ViewModels;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.Operations.ViewModels;
using QMM.App.Queue.ViewModels;
using QMM.App.Shell.Abstractions;
using QMM.App.Shell.Services;
using QMM.App.Shell.ViewModels;
using QMM.App.Threading.Abstractions;
using QMM.App.Threading.Services;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.LoadOrder.Services;
using QMM.Core.Logging.Services;
using QMM.Core.ModLists.Services;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Services;
using QMM.Core.Queue.Services;
using QMM.Core.Storage.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Authors.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Game.Services;
using QMM.Tests.Common.Import.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Lifetime.Services;
using QMM.Tests.Common.LoadFailures.Services;
using QMM.Tests.Common.Logging.Services;
using QMM.Tests.Common.ModBackups.Services;
using QMM.Tests.Common.ModLists.Services;
using QMM.Tests.Common.ModPrefs.Services;
using QMM.Tests.Common.ModUpdates.Services;
using QMM.Tests.Common.Operations.Services;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.Common.Removal.Services;
using QMM.Tests.Common.SelfRemoval.Services;
using QMM.Tests.Common.SelfUpdate.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Setup.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Threading.Services;
using QMM.Tests.Common.Time.Services;
using QMM.Tests.Common.Versioning.Services;
using QMM.Tests.Common.WorkshopBrowser.Services;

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
    /// The clipboard the log drawer's Copy writes to.
    /// </summary>
    public RecordingClipboard Clipboard { get; } = new();

    /// <summary>
    /// The ⚠ markers shown by the Mods and Game menus. All hidden until a test updates them.
    /// </summary>
    public OperationMarkersViewModel Markers { get; } = new();

    /// <summary>
    /// The Settings window opened by the banner's "Open settings" and File → Settings. Records the calls.
    /// </summary>
    public RecordingSettingsWindowOpener SettingsWindow { get; } = new();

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
    /// The pages opened by the details panel's "Source page".
    /// </summary>
    public RecordingPageOpener Pages { get; } = new();

    /// <summary>
    /// The details panel's author lookup.
    /// </summary>
    public ScriptedModAuthorResolver Authors { get; } = new();

    /// <summary>
    /// The clock the library reads the session start from ("New" badges).
    /// </summary>
    public FakeClock Clock { get; } = new();

    /// <summary>
    /// The log session whose folder Help → Open log folder opens.
    /// </summary>
    public FakeLogSession LogSession { get; } = new();

    /// <summary>
    /// The log drawer's Clear starts its new log file here.
    /// </summary>
    public FakeNewLogFileStarter NewLogFile { get; } = new();

    /// <summary>
    /// The URLs opened from the About dialog.
    /// </summary>
    public RecordingShellLauncher Shell { get; } = new();

    /// <summary>
    /// The dispatcher used by the log pane and the status notes. Defaults to running work at once.
    /// </summary>
    public IUiDispatcher Dispatcher { get; init; } = new ImmediateUiDispatcher();

    /// <summary>
    /// The workflow behind Help → Check for QMM updates. Records the calls.
    /// </summary>
    public RecordingSelfUpdateWorkflow SelfUpdate { get; } = new();

    /// <summary>
    /// Records More → Remove QMM from this computer.
    /// </summary>
    public RecordingQmmRemovalWorkflow QmmRemoval { get; } = new();

    /// <summary>
    /// The library loader. Returns an empty library until a test sets its snapshot.
    /// </summary>
    public FakeLibraryLoader LibraryLoader { get; } = new();

    /// <summary>
    /// The game's <c>modprefs.json</c>, written by Save and clean up. Empty lists until a
    /// test sets it (or calls <see cref="UseLibrary" />).
    /// </summary>
    public FakeModPrefsStore ModPrefs { get; } = new();

    /// <summary>
    /// The <c>Player.log</c> the library reads load failures from. There is none until a test sets its report.
    /// </summary>
    public FakePlayerLogReader PlayerLog { get; } = new();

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
    /// The backup workflow behind the details panel, the rows and More → Back up all mods.
    /// </summary>
    public RecordingModBackupWorkflow Backup { get; } = new();

    /// <summary>
    /// The file system thumbnails are read from.
    /// </summary>
    public FakeFileSystem FileSystem { get; } = new();

    /// <summary>
    /// The import workflow behind Add from archive, Add folder and dropping. Records the calls.
    /// </summary>
    public RecordingModImportWorkflow ImportWorkflow { get; } = new();

    /// <summary>
    /// The file and folder pickers of Add from archive and Add folder. Cancelled unless a test queues a path.
    /// </summary>
    public ScriptedFilePicker FilePicker { get; } = new();

    /// <summary>
    /// The mod update commands' workflow. Records the calls.
    /// </summary>
    public RecordingModUpdateWorkflow ModUpdateWorkflow { get; } = new();

    /// <summary>
    /// The Pin and Unpin behind the details panel, recording its calls.
    /// </summary>
    public RecordingModPinWorkflow PinWorkflow { get; } = new();

    /// <summary>
    /// The update tiles of the download strip.
    /// </summary>
    public UpdateStripViewModel UpdateStrip => field ??= new UpdateStripViewModel(Dispatcher);

    /// <summary>
    /// The newest versions the last update check found, which the library's statuses follow. Empty until a test
    /// applies a check result.
    /// </summary>
    public ModUpdateStatusCache UpdateStatuses { get; } = new(new FixedAppDataLocation(Path.GetTempPath()));

    /// <summary>
    /// The requests to scan the library again, raised by updates.
    /// </summary>
    public LibraryRefreshRequests RefreshRequests { get; } = new();

    /// <summary>
    /// The download queue shown by the queue panel. Empty until a test adds entries.
    /// </summary>
    public FakeDownloadQueue Queue { get; } = new();

    /// <summary>
    /// The workflow behind Add by ID/URL. Records the calls; cancelled unless a test sets a notice.
    /// </summary>
    public ScriptedAddToQueueWorkflow AddToQueue { get; } = new();

    /// <summary>
    /// The workflow behind Download queue. Records the calls; an empty run unless a test sets a result.
    /// </summary>
    public ScriptedDownloadQueueWorkflow DownloadQueue { get; } = new();

    /// <summary>
    /// The Workshop browser opened by Mods → Open Workshop browser and the queue panel's double-click. Records the calls.
    /// </summary>
    public RecordingWorkshopBrowserOpener Browser { get; } = new();

    /// <summary>
    /// The Required items check after Add by link or ID. Records the entries.
    /// </summary>
    public RecordingRequiredItemsCheck RequiredItems { get; } = new();

    /// <summary>
    /// The mod lists file.
    /// </summary>
    public FakeModListStore ModLists { get; } = new();

    /// <summary>
    /// The <c>settings.json</c> the pane sizes are read from and saved to. Empty until a test sets it.
    /// </summary>
    public InMemorySettingsStore Settings { get; } = new();

    /// <summary>
    /// When set, the library decorates its rows with it instead of <see cref="BuildRowDecorator" />.
    /// </summary>
    public IModRowDecorator? RowDecorator { get; set; }

    /// <summary>
    /// Builds the pane sizes over <see cref="Settings" />.
    /// </summary>
    public PaneLayoutViewModel BuildPanes() => new(Settings, NullLogger<PaneLayoutViewModel>.Instance);

    /// <summary>
    /// Builds the Inactive list's sort menu for <paramref name="library" /> over <see cref="Settings" />,
    /// <see cref="Authors" /> and <see cref="Dispatcher" />; <see cref="InactiveSortViewModel.StartAsync" /> attaches it.
    /// </summary>
    public InactiveSortViewModel BuildInactiveSort(LibraryViewModel library) =>
        BuildInactiveSort(library, NullLogger<InactiveSortViewModel>.Instance);

    /// <summary>
    /// Builds the Inactive list's sort menu like <see cref="BuildInactiveSort(LibraryViewModel)" />, logging to
    /// <paramref name="logger" />.
    /// </summary>
    public InactiveSortViewModel BuildInactiveSort(LibraryViewModel library, ILogger<InactiveSortViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(library);
        return new(
            library.Inactive,
            new InactiveSortSettings(Settings, NullLogger<InactiveSortSettings>.Instance),
            new ModRowOrdering(),
            new ModAuthorSortNames(Authors),
            Dispatcher,
            logger);
    }

    /// <summary>
    /// Builds the Mod list ▾ menu over <paramref name="library" />, <see cref="ModLists" /> and the same fakes as
    /// <see cref="Build" />; its status-bar notes go to <paramref name="notes" /> (new notes when omitted), the log of its
    /// workflows to <paramref name="logger" /> and the log of the after-save sync to <paramref name="syncLogger" />
    /// (nowhere when omitted).
    /// </summary>
    public ModListMenuViewModel BuildModLists(
        LibraryViewModel library,
        IModListSession? session = null,
        IStatusNotes? notes = null,
        ILogger<ModListSwitchWorkflow>? logger = null,
        ILogger<CurrentListSync>? syncLogger = null)
    {
        session ??= new ModListSession(ModLists, NullLogger<ModListSession>.Instance);
        var saves = new ModListSaveReporter(Dialogs, NullLogger<ModListSaveReporter>.Instance);
        var sync = new CurrentListSync(
            session,
            new ModListComposer(),
            BuildCurrentListTracker(session),
            library,
            library,
            saves,
            syncLogger ?? NullLogger<CurrentListSync>.Instance);
        var workflow = new ModListSwitchWorkflow(
            session,
            new ModListComposer(),
            new ModListFileTransfer(
                new ModListFiles(FileSystem, new AtomicFileWriter(FileSystem), new GitHubUrls()),
                FilePicker,
                Dialogs,
                new FolderNameSanitizer(),
                NullLogger<ModListFileTransfer>.Instance),
            new MissingModsOffer(
                new ModListComposer(),
                Dialogs,
                new ShortListFormatter(),
                new GitHubUrls(),
                AddToQueue,
                new ModPageLinks(new WorkshopAddresses(), new GitHubUrls())),
            sync,
            library,
            library,
            Dialogs,
            saves,
            logger ?? NullLogger<ModListSwitchWorkflow>.Instance);
        return new(session, workflow, notes ?? new StatusNotes(Dispatcher));
    }

    /// <summary>
    /// Builds and starts the tracker that keeps the current list of <paramref name="session" /> in step with the library
    /// built last (<see cref="StagedOrder" />).
    /// </summary>
    public CurrentListTracker BuildCurrentListTracker(IModListSession session)
    {
        var tracker = new CurrentListTracker(
            StagedOrder ?? throw new InvalidOperationException("Build the library first."),
            session,
            StagedOrderEditor!,
            Dispatcher,
            NullLogger<CurrentListTracker>.Instance);
        tracker.Start();
        return tracker;
    }

    /// <summary>
    /// What the running download works on: shared by the queue panel's status resolver and any runner a test builds.
    /// </summary>
    public QueueActivity QueueActivity { get; } = new();

    /// <summary>
    /// The clock behind the elapsed time in progress steps: it stands still until a test advances it.
    /// </summary>
    public FakeTimeProvider Time { get; } = new();

    /// <summary>
    /// Builds the queue panel's view model over <paramref name="library" /> and the same fakes as <see cref="Build" />.
    /// </summary>
    public DownloadQueueViewModel BuildQueue(LibraryViewModel library, IStatusNotes notes) =>
        new(
            Queue,
            AddToQueue,
            DownloadQueue,
            new QueueStatusResolver(new ModVersionComparer(), QueueActivity),
            library,
            library,
            Browser,
            notes,
            Dispatcher,
            new PageOpener(Shell, Dialogs, NullLogger<PageOpener>.Instance),
            new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()),
            UpdateStrip,
            RequiredItems);

    /// <summary>
    /// Builds the import view model over <paramref name="library" /> and the same fakes as <see cref="Build" />.
    /// </summary>
    public ModImportViewModel BuildImport(LibraryViewModel library) => new(ImportWorkflow, FilePicker, library);

    /// <summary>
    /// Makes every scan return <paramref name="snapshot" /> and puts its load order in <see cref="ModPrefs" />.
    /// </summary>
    public MainWindowViewModelBuilder UseLibrary(LibrarySnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        LibraryLoader.Snapshot = snapshot;
        ModPrefs.Current = snapshot.LoadOrder;
        return this;
    }

    /// <summary>
    /// The thumbnail loader of the details panel: the real one over <see cref="FileSystem" /> unless a test sets a
    /// scripted one.
    /// </summary>
    public IThumbnailLoader Thumbnails
    {
        get => field ??= new ThumbnailLoader(FileSystem, NullLogger<ThumbnailLoader>.Instance);
        set;
    }

    /// <summary>
    /// The staged load order of the library built last.
    /// </summary>
    public IStagedLoadOrder? StagedOrder { get; private set; }

    /// <summary>
    /// The staged-order editor of the library built last.
    /// </summary>
    public IStagedOrderEditor? StagedOrderEditor { get; private set; }

    /// <summary>
    /// Builds the library view model alone, over the same fakes as <see cref="Build" />.
    /// </summary>
    public LibraryViewModel BuildLibrary() => BuildLibrary(BuildModUpdates());

    /// <summary>
    /// Builds the mod update commands over <see cref="ModUpdateWorkflow" /> and <see cref="PinWorkflow" />, logging to <paramref name="logger" /> when
    /// given.
    /// </summary>
    public ModUpdatesViewModel BuildModUpdates(ILogger<ModUpdatesViewModel>? logger = null) =>
        new(ModUpdateWorkflow, PinWorkflow, Dispatcher, new ElapsedProgressFactory(Time), logger ?? NullLogger<ModUpdatesViewModel>.Instance);

    /// <summary>
    /// Builds the library view model alone, with <paramref name="modUpdates" /> behind the rows' Update and Sync.
    /// </summary>
    public LibraryViewModel BuildLibrary(ModUpdatesViewModel modUpdates)
    {
        var formatter = BuildLabelFormatter();
        var loadOrderService = new LoadOrderService(ModPrefs, new LoadOrderEditor(), NullLogger<LoadOrderService>.Instance);
        var tracker = new OperationTracker();
        var stagedOrder = new StagedLoadOrder(new LoadOrderStaging());
        var editor = new StagedOrderEditor(
            stagedOrder,
            new LoadOrderStaging(),
            new LoadOrderSorter(),
            loadOrderService,
            Guard,
            tracker,
            Dialogs,
            NullLogger<StagedOrderEditor>.Instance);
        StagedOrder = stagedOrder;
        StagedOrderEditor = editor;
        return new(
            stagedOrder,
            editor,
            RowDecorator ?? BuildRowDecorator(),
            new ModRowFactory(formatter, modUpdates, Backup, Clock),
            BuildDetailsFactory(),
            new LibrarySelectionFactory(),
            Removal,
            new ModListCleanUpWorkflow(
                LibraryLoader,
                loadOrderService,
                Guard,
                tracker,
                Dialogs,
                NullLogger<ModListCleanUpWorkflow>.Instance),
            BuildPlayerLogCheck(),
            UpdateStatuses,
            BuildScanCoordinatorFactory(tracker),
            modUpdates,
            Dispatcher);
    }

    /// <summary>
    /// Builds the library's scan coordinator factory over <see cref="LibraryLoader" />, the Player.log check,
    /// <see cref="Guard" />, <see cref="Preflight" />, <paramref name="tracker" />, <see cref="Dialogs" />,
    /// <see cref="RefreshRequests" /> and <see cref="Dispatcher" />.
    /// </summary>
    public LibraryScanCoordinatorFactory BuildScanCoordinatorFactory(IOperationTracker tracker) =>
        new(
            LibraryLoader,
            BuildPlayerLogCheck(),
            Guard,
            Preflight,
            tracker,
            Dialogs,
            RefreshRequests,
            Dispatcher,
            NullLogger<LibraryScanCoordinator>.Instance);

    /// <summary>
    /// Builds the library's title and source formatter.
    /// </summary>
    public static ModLabelFormatter BuildLabelFormatter() => new(new ModSourceDetector());

    /// <summary>
    /// Builds the library's local time formatter.
    /// </summary>
    public static LocalTimeFormatter BuildLocalTimeFormatter() => new(TimeProvider.System);

    /// <summary>
    /// Builds the row decorator over <see cref="UpdateStatuses" />.
    /// </summary>
    public ModRowDecorator BuildRowDecorator() =>
        new(
            new ModStatusResolver(UpdateStatuses, new ModVersionComparer()),
            new ModProblemDetector(),
            UpdateStatuses,
            new ModStateFormatter(BuildLocalTimeFormatter()));

    /// <summary>
    /// Builds the details panel factory over <see cref="Thumbnails" />, <see cref="Pages" />, <see cref="Folders" />,
    /// <see cref="Removal" /> and <see cref="Backup" />.
    /// </summary>
    public ModDetailsViewModelFactory BuildDetailsFactory() =>
        new(
            Thumbnails,
            new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()),
            Pages,
            Folders,
            Removal,
            Backup,
            Authors,
            NullLogger<ModDetailsViewModel>.Instance);

    /// <summary>
    /// Builds the Player.log check over <see cref="PlayerLog" />, <see cref="Guard" />, <see cref="Preflight" /> and
    /// <see cref="Dialogs" />.
    /// </summary>
    public PlayerLogCheckWorkflow BuildPlayerLogCheck() =>
        new(
            Guard,
            Preflight,
            PlayerLog,
            Dialogs,
            new LogFileOpener(Shell, NullLogger<LogFileOpener>.Instance),
            BuildLocalTimeFormatter(),
            NullLogger<PlayerLogCheckWorkflow>.Instance);

    /// <summary>
    /// Builds the status bar alone, over the same fakes as <see cref="Build" />, with its own library, mod update
    /// commands, log drawer and queue; status notes go to <paramref name="notes" />.
    /// </summary>
    public StatusBarViewModel BuildStatusBar(IStatusNotes notes)
    {
        var modUpdates = BuildModUpdates();
        var library = BuildLibrary(modUpdates);
        return new StatusBarViewModel(notes, modUpdates, library, Game, Dialogs, BuildLogPane(), BuildQueue(library, notes), Markers);
    }

    /// <summary>
    /// Builds the log drawer over <see cref="LogFeed" />.
    /// </summary>
    public LogPaneViewModel BuildLogPane() =>
        new(LogFeed, Dispatcher, BuildLogExporter(), Dialogs, LogSession, Folders, NewLogFile);

    /// <summary>
    /// Builds the log drawer's Copy and Export over <see cref="Clipboard" />, <see cref="FilePicker" /> and
    /// <see cref="FileSystem" />, logging to <paramref name="logger" /> (by default nowhere).
    /// </summary>
    public LogExporter BuildLogExporter(ILogger<LogExporter>? logger = null) =>
        new(Clipboard, FilePicker, FileSystem, Dialogs, Clock, logger ?? NullLogger<LogExporter>.Instance);

    /// <summary>
    /// Builds the view model. Each call creates new notes, banner, log pane and library, with the Inactive list's sort
    /// menu attached.
    /// </summary>
    public MainWindowViewModel Build()
    {
        IStatusNotes notes = new StatusNotes(Dispatcher);
        var modUpdates = BuildModUpdates();
        var library = BuildLibrary(modUpdates);

        // As the startup step does; over the in-memory settings it completes at once.
        _ = BuildInactiveSort(library).StartAsync();
        var import = BuildImport(library);
        var queue = BuildQueue(library, notes);
        var logPane = BuildLogPane();
        return new MainWindowViewModel(
            new TopBarViewModel(
                new FileMenuViewModel(Lifetime, SettingsWindow, QmmRemoval),
                new ModsMenuViewModel(Markers, library, import, queue, modUpdates, Browser, Backup),
                new GameMenuViewModel(Markers, Game),
                new HelpMenuViewModel(logPane, Dialogs, new FixedVersionProvider(), new PageOpener(Shell, Dialogs, NullLogger<PageOpener>.Instance), new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()), SelfUpdate),
                BuildModLists(library, notes: notes)),
            new SetupBannerViewModel(SettingsWindow),
            new StatusBarViewModel(notes, modUpdates, library, Game, Dialogs, logPane, queue, Markers),
            logPane,
            library,
            import,
            queue,
            BuildPanes());
    }
}