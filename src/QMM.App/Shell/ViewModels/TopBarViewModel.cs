using QMM.App.ModLists.ViewModels;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// View model for the main window's top bar: the Mod list ▾, the Add mod menu, Workshop, Updates, Settings and the More
/// menu, whose items come from the File, Mods, Game and Help menus.
/// </summary>
public sealed class TopBarViewModel
{
    public TopBarViewModel(
        FileMenuViewModel fileMenu,
        ModsMenuViewModel modsMenu,
        GameMenuViewModel gameMenu,
        HelpMenuViewModel helpMenu,
        ModListMenuViewModel modLists)
    {
        ArgumentNullException.ThrowIfNull(fileMenu);
        ArgumentNullException.ThrowIfNull(modsMenu);
        ArgumentNullException.ThrowIfNull(gameMenu);
        ArgumentNullException.ThrowIfNull(helpMenu);
        ArgumentNullException.ThrowIfNull(modLists);
        FileMenu = fileMenu;
        ModsMenu = modsMenu;
        GameMenu = gameMenu;
        HelpMenu = helpMenu;
        ModLists = modLists;
    }

    /// <summary>
    /// Settings, Remove QMM from this computer and Exit.
    /// </summary>
    public FileMenuViewModel FileMenu { get; }

    /// <summary>
    /// The Add mod menu, Workshop, Updates and the mod commands of the More menu.
    /// </summary>
    public ModsMenuViewModel ModsMenu { get; }

    /// <summary>
    /// Launch game and the folder commands of the More menu.
    /// </summary>
    public GameMenuViewModel GameMenu { get; }

    /// <summary>
    /// The help commands of the More menu.
    /// </summary>
    public HelpMenuViewModel HelpMenu { get; }

    /// <summary>
    /// The Mod list ▾.
    /// </summary>
    public ModListMenuViewModel ModLists { get; }
}