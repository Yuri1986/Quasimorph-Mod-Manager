using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Shell.Views;
using QMM.Core.Operations.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Shell.WhenSetupIsIncomplete;

/// <summary>
/// Spec "Setup banner and guarded items": an Add mod item whose settings are invalid shows ⚠ and names them.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldMarkTheGuardedItems
{
    private readonly HeadlessSession _session;

    public ShouldMarkTheGuardedItems(HeadlessSession session)
    {
        _session = session;
    }

    private sealed record ItemState(bool WarningVisible, string? ToolTip);

    private Task<Dictionary<string, ItemState>> ReadAddModMenu(Action<MainWindowViewModelBuilder> arrange) =>
        _session.Dispatch(() =>
        {
            var builder = new MainWindowViewModelBuilder();
            arrange(builder);
            var window = new MainWindow { DataContext = builder.Build() };
            window.Show();

            var button = window.GetVisualDescendants()
                .OfType<Button>()
                .Single(candidate => AutomationProperties.GetAutomationId(candidate) == "TopBar.AddMod");
            var flyout = (MenuFlyout)button.Flyout!;
            flyout.ShowAt(button);
            Dispatcher.UIThread.RunJobs();
            var items = flyout.Items.OfType<MenuItem>().ToDictionary(
                item => AutomationProperties.GetAutomationId(item) ?? string.Empty,
                item => new ItemState(
                    item.GetLogicalDescendants().OfType<Control>().Any(control =>
                        AutomationProperties.GetAutomationId(control)?.EndsWith(".Warning", StringComparison.Ordinal) == true
                        && control.IsVisible),
                    ToolTip.GetTip(item) as string));
            flyout.Hide();
            window.Close();
            return items;
        });

    [Test]
    public async Task WithAWarningIconAndTheReasonAsTooltip()
    {
        var items = await ReadAddModMenu(builder =>
            builder.Markers[Operation.AddFromWorkshop].Update(["SteamCMD: not found"]));

        var byId = items["TopBar.AddMod.ById"];
        await Assert.That(byId.WarningVisible).IsTrue();
        await Assert.That(byId.ToolTip!).Contains("SteamCMD: not found");
    }

    [Test]
    public async Task LeavingTheOtherItemsAlone()
    {
        var items = await ReadAddModMenu(builder =>
            builder.Markers[Operation.AddFromWorkshop].Update(["SteamCMD: not found"]));

        var folder = items["TopBar.AddMod.FromFolder"];
        await Assert.That(folder.WarningVisible).IsFalse();
        await Assert.That(folder.ToolTip).IsEqualTo("Install mods from an unpacked folder (it is copied, not moved)");
    }

    [Test]
    public async Task WithoutWarningsWhenSetupIsComplete()
    {
        var items = await ReadAddModMenu(_ => { });

        await Assert.That(items.Values.Where(item => item.WarningVisible)).IsEmpty();
    }
}