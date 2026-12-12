using System.Windows.Input;

using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Shell.WhenUsingMenuCommands;

public class ForEveryItem
{
    private static IEnumerable<ICommand> AllMenuCommands()
    {
        var viewModel = new MainWindowViewModelBuilder().Build();
        object[] menus = [viewModel.TopBar.FileMenu, viewModel.TopBar.ModsMenu, viewModel.TopBar.GameMenu, viewModel.TopBar.HelpMenu];
        return menus.SelectMany(menu => menu.GetType().GetProperties()
            .Where(p => typeof(ICommand).IsAssignableFrom(p.PropertyType))
            .Select(p => (ICommand)p.GetValue(menu)!));
    }

    [Test]
    public async Task TheBuiltItemsAreAvailable()
    {
        // Exit (F06); Settings, Open mods folder, Open game data folder, Open log folder and About (F08); Clean up mod
        // list (F15); Add from archive and Add folder (F16); Add by ID/URL (F13); Open Workshop browser (F19); Check for
        // mod updates, Update all and Sync all unknown (F18); Check for QMM updates (F22); Remove QMM from this computer
        // (ADR 0014); Back up all mods (issue #138). Refresh, Auto-sort, Download and Launch game are buttons of the status bar, the library and the
        // download strip, not menu items.
        var available = AllMenuCommands().ToList();

        await Assert.That(available.Count).IsEqualTo(17);
        await Assert.That(available.All(command => command.CanExecute(null))).IsTrue();
    }
}