using System.Windows.Input;

using QMM.App.Shell.Models;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Shell.WhenUsingMenuCommands;

public partial class ForUnimplementedItems
{
    private static IEnumerable<ICommand> AllMenuCommands()
    {
        var viewModel = new MainWindowViewModelBuilder().Build();
        object[] menus = [viewModel.FileMenu, viewModel.ModsMenu, viewModel.GameMenu, viewModel.HelpMenu];
        return menus.SelectMany(menu => menu.GetType().GetProperties()
            .Where(p => typeof(ICommand).IsAssignableFrom(p.PropertyType))
            .Select(p => (ICommand)p.GetValue(menu)!));
    }

    [Test]
    public async Task EveryStubCannotRun()
    {
        var stubs = AllMenuCommands().OfType<UnavailableCommand>().ToList();

        await Assert.That(stubs.Count).IsEqualTo(0);
        await Assert.That(stubs.All(command => !command.CanExecute(null))).IsTrue();
    }

    [Test]
    public async Task EveryStubNamesItsFeature()
    {
        var tooltips = AllMenuCommands().OfType<UnavailableCommand>().Select(command => command.ToolTip).ToList();

        await Assert.That(tooltips.All(tip => MyRegex().IsMatch(tip)))
            .IsTrue();
    }

    [Test]
    public async Task TheBuiltItemsAreAvailable()
    {
        // Exit (F06); Settings, the three Game items, Open log folder and About (F08); Refresh
        // (F14); Auto-sort load order and Clean up mod list (F15); Add from archive and Add folder (F16); Add by ID/URL
        // and Download queue (F13); Open Workshop browser (F19); Check for mod updates, Update all and Sync all unknown
        // (F18); Check for QMM updates (F22); Remove QMM from this computer (ADR 0014).
        var available = AllMenuCommands().Where(command => command is not UnavailableCommand).ToList();

        await Assert.That(available.Count).IsEqualTo(20);
        await Assert.That(available.All(command => command.CanExecute(null))).IsTrue();
    }

    [System.Text.RegularExpressions.GeneratedRegex("^Coming in F\\d\\d$")]
    private static partial System.Text.RegularExpressions.Regex MyRegex();
}