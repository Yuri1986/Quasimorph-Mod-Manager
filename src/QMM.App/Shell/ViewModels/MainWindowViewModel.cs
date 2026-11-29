using QMM.App.Library.ViewModels;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// View model for the main window: the menus, the setup banner, the status bar, the log pane and the library. The
/// download queue (F13) adds its view model here.
/// </summary>
public sealed class MainWindowViewModel(
    FileMenuViewModel fileMenu,
    ModsMenuViewModel modsMenu,
    GameMenuViewModel gameMenu,
    HelpMenuViewModel helpMenu,
    SetupBannerViewModel setupBanner,
    StatusBarViewModel statusBar,
    LogPaneViewModel logPane,
    LibraryViewModel library)
{
    /// <summary>
    /// The window title.
    /// </summary>
    public string Title { get; } = Core.ProductInfo.DisplayName;

    /// <summary>
    /// The File menu.
    /// </summary>
    public FileMenuViewModel FileMenu { get; } = fileMenu;

    /// <summary>
    /// The Mods menu.
    /// </summary>
    public ModsMenuViewModel ModsMenu { get; } = modsMenu;

    /// <summary>
    /// The Game menu.
    /// </summary>
    public GameMenuViewModel GameMenu { get; } = gameMenu;

    /// <summary>
    /// The Help menu.
    /// </summary>
    public HelpMenuViewModel HelpMenu { get; } = helpMenu;

    /// <summary>
    /// The "Setup incomplete" banner.
    /// </summary>
    public SetupBannerViewModel SetupBanner { get; } = setupBanner;

    /// <summary>
    /// The status bar.
    /// </summary>
    public StatusBarViewModel StatusBar { get; } = statusBar;

    /// <summary>
    /// The log pane.
    /// </summary>
    public LogPaneViewModel LogPane { get; } = logPane;

    /// <summary>
    /// The library list and the Problems panel.
    /// </summary>
    public LibraryViewModel Library { get; } = library;
}