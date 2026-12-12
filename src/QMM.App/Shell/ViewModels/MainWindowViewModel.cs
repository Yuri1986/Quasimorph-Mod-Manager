using QMM.App.Import.ViewModels;
using QMM.App.Library.ViewModels;
using QMM.App.Queue.ViewModels;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// View model for the main window: the top bar with its menus, the setup banner, the status bar, the log drawer, the
/// library with the details panel and its pane sizes, the download strip and the drop target for archives.
/// </summary>
public sealed class MainWindowViewModel
{
    public MainWindowViewModel(
        TopBarViewModel topBar,
        SetupBannerViewModel setupBanner,
        StatusBarViewModel statusBar,
        LogPaneViewModel logPane,
        LibraryViewModel library,
        ModImportViewModel import,
        DownloadQueueViewModel queue,
        PaneLayoutViewModel panes)
    {
        ArgumentNullException.ThrowIfNull(topBar);
        ArgumentNullException.ThrowIfNull(setupBanner);
        ArgumentNullException.ThrowIfNull(statusBar);
        ArgumentNullException.ThrowIfNull(logPane);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(import);
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(panes);
        TopBar = topBar;
        SetupBanner = setupBanner;
        StatusBar = statusBar;
        LogPane = logPane;
        Library = library;
        Import = import;
        Queue = queue;
        Panes = panes;
    }

    /// <summary>
    /// The window title.
    /// </summary>
    public string Title { get; } = Core.ProductInfo.DisplayName;

    /// <summary>
    /// The top bar: the Mod list ▾ and the menus.
    /// </summary>
    public TopBarViewModel TopBar { get; }

    /// <summary>
    /// The "Setup incomplete" banner.
    /// </summary>
    public SetupBannerViewModel SetupBanner { get; }

    /// <summary>
    /// The status bar.
    /// </summary>
    public StatusBarViewModel StatusBar { get; }

    /// <summary>
    /// The log pane.
    /// </summary>
    public LogPaneViewModel LogPane { get; }

    /// <summary>
    /// The library lists and the details panel.
    /// </summary>
    public LibraryViewModel Library { get; }

    /// <summary>
    /// Imports archives and folders dropped on the window.
    /// </summary>
    public ModImportViewModel Import { get; }

    /// <summary>
    /// The download queue panel.
    /// </summary>
    public DownloadQueueViewModel Queue { get; }

    /// <summary>
    /// The proportions of the details panel and the two lists, which the splitters change.
    /// </summary>
    public PaneLayoutViewModel Panes { get; }
}