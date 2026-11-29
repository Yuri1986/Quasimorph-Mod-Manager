using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.LogicalTree;

using QMM.App.Shell.Views;
using QMM.Core.Operations.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Shell.WhenSetupIsIncomplete;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldMarkTheGuardedItems(HeadlessSession session)
{
    private sealed record ItemState(bool WarningVisible, string? ToolTip);

    private Task<Dictionary<string, ItemState>> ReadModsMenu(Action<MainWindowViewModelBuilder> arrange) =>
        session.Dispatch(() =>
        {
            var builder = new MainWindowViewModelBuilder();
            arrange(builder);
            var window = new MainWindow { DataContext = builder.Build() };
            window.Show();

            var mods = window.GetLogicalDescendants()
                .OfType<MenuItem>()
                .Single(m => AutomationProperties.GetAutomationId(m) == "Menu.Mods");
            mods.Open();
            mods.UpdateLayout();
            var items = mods.Items.OfType<MenuItem>().ToDictionary(
                item => AutomationProperties.GetAutomationId(item) ?? string.Empty,
                item => new ItemState(item.Icon is TextBlock { IsVisible: true }, ToolTip.GetTip(item) as string));
            mods.Close();
            window.Close();
            return items;
        });

    [Test]
    public async Task WithAWarningIconAndTheReasonAsTooltip()
    {
        var items = await ReadModsMenu(builder =>
            builder.Markers[Operation.Reorder].Update(["Game data folder: not set"]));

        var autoSort = items["Menu.Mods.AutoSortLoadOrder"];
        await Assert.That(autoSort.WarningVisible).IsTrue();
        await Assert.That(autoSort.ToolTip!).Contains("Game data folder: not set");
    }

    [Test]
    public async Task LeavingTheOtherItemsAlone()
    {
        var items = await ReadModsMenu(builder =>
            builder.Markers[Operation.Reorder].Update(["Game data folder: not set"]));

        var refresh = items["Menu.Mods.Refresh"];
        await Assert.That(refresh.WarningVisible).IsFalse();
        await Assert.That(refresh.ToolTip).IsEqualTo("Scan the mods folder again");
    }

    [Test]
    public async Task WithoutWarningsWhenSetupIsComplete()
    {
        var items = await ReadModsMenu(_ => { });

        await Assert.That(items.Values.Where(item => item.WarningVisible)).IsEmpty();
    }
}