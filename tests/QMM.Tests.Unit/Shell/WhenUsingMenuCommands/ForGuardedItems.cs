using System.Windows.Input;

using QMM.App.Operations.ViewModels;
using QMM.Core.Operations.Models;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Shell.WhenUsingMenuCommands;

public class ForGuardedItems
{
    // Menu commands that run no guarded operation. Opening the browser changes nothing; adding from it goes through
    // the download queue, which is guarded.
    private static readonly string[] Unguarded = ["OpenWorkshopBrowserCommand", "BackUpAllCommand"];

    private readonly MainWindowViewModelBuilder _builder = new();

    private IEnumerable<(object Menu, string Command)> ModCommands()
    {
        var viewModel = _builder.Build();
        object[] menus = [viewModel.TopBar.ModsMenu, viewModel.TopBar.GameMenu];
        return menus.SelectMany(menu => menu.GetType().GetProperties()
            .Where(p => typeof(ICommand).IsAssignableFrom(p.PropertyType))
            .Select(p => (menu, p.Name)));
    }

    private static OperationMarkerViewModel? MarkerOf(object menu, string command) =>
        menu.GetType().GetProperty(command.Replace("Command", "Marker", StringComparison.Ordinal))?.GetValue(menu)
            as OperationMarkerViewModel;

    [Test]
    public async Task EveryModsAndGameCommandHasAMarkerOrIsListedAsUnguarded()
    {
        var missing = ModCommands()
            .Where(item => !Unguarded.Contains(item.Command) && MarkerOf(item.Menu, item.Command) is null)
            .Select(item => item.Command)
            .ToList();

        await Assert.That(missing).IsEmpty();
    }

    [Test]
    public async Task UnguardedCommandsHaveNoMarker()
    {
        var marked = ModCommands()
            .Where(item => Unguarded.Contains(item.Command) && MarkerOf(item.Menu, item.Command) is not null)
            .Select(item => item.Command)
            .ToList();

        await Assert.That(marked).IsEmpty();
    }

    [Test]
    public async Task MarkersAreTheSharedOnes()
    {
        var viewModel = _builder.Build();

        await Assert.That(viewModel.TopBar.ModsMenu.UpdateAllMarker).IsSameReferenceAs(_builder.Markers[Operation.Update]);
        await Assert.That(viewModel.TopBar.ModsMenu.CleanUpModListMarker)
            .IsSameReferenceAs(_builder.Markers[Operation.CleanUpModList]);
        await Assert.That(viewModel.TopBar.GameMenu.OpenModsFolderMarker)
            .IsSameReferenceAs(_builder.Markers[Operation.OpenModsFolder]);
    }

    [Test]
    public async Task MarkerShowsTheReasonsAndHidesWithoutThem()
    {
        var marker = new OperationMarkerViewModel(Operation.Install);

        marker.Update(["Mods folder: not set"]);
        var shownWarning = marker.HasWarning;
        var shownToolTip = marker.ToolTip;
        marker.Update([]);

        await Assert.That(shownWarning).IsTrue();
        await Assert.That(shownToolTip).IsEqualTo($"Setup needed:{Environment.NewLine}Mods folder: not set");
        await Assert.That(marker.HasWarning).IsFalse();
        await Assert.That(marker.ToolTip).IsNull();
    }
}