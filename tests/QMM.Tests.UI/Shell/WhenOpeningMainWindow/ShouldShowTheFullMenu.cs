using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.LogicalTree;

using QMM.App.Shell.Models;
using QMM.App.Shell.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Shell.WhenOpeningMainWindow;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowTheFullMenu(HeadlessSession session)
{
    // The spec's "Application menu" table, in order.
    private static readonly string[] ExpectedItems =
    [
        "Menu.File.Settings", "Menu.File.FirstRunWizard", "Menu.File.Exit",
        "Menu.Mods.AddById", "Menu.Mods.AddFromArchive", "Menu.Mods.AddFolder", "Menu.Mods.OpenWorkshopBrowser",
        "Menu.Mods.DownloadQueue", "Menu.Mods.CheckForModUpdates", "Menu.Mods.UpdateAll", "Menu.Mods.SyncAllUnknown",
        "Menu.Mods.AutoSortLoadOrder", "Menu.Mods.CleanUpModList", "Menu.Mods.Refresh",
        "Menu.Game.LaunchGame", "Menu.Game.OpenModsFolder", "Menu.Game.OpenGameDataFolder",
        "Menu.Help.CheckForQmmUpdates", "Menu.Help.OpenLogFolder", "Menu.Help.About",
    ];

    private sealed record ItemState(string AutomationId, bool HasCommand, bool IsStub, bool IsEnabled, string? ToolTip,
        string? StubToolTip);

    private Task<List<ItemState>> ReadItems() => session.Dispatch(() =>
    {
        var window = new MainWindow { DataContext = new MainWindowViewModelBuilder().Build() };
        window.Show();

        var menu = window.GetLogicalDescendants()
            .OfType<Menu>()
            .Single(m => AutomationProperties.GetAutomationId(m) == "MainMenu");
        var result = menu.Items.OfType<MenuItem>().SelectMany(OpenAndReadItems).ToList();

        window.Close();
        return result;
    });

    // Items are only enabled or disabled by their command once their submenu is open.
    private static List<ItemState> OpenAndReadItems(MenuItem top)
    {
        top.Open();
        top.UpdateLayout();
        var items = top.Items.OfType<MenuItem>()
            .Select(item => new ItemState(
                AutomationProperties.GetAutomationId(item) ?? string.Empty,
                item.Command is not null,
                item.Command is UnavailableCommand,
                item.IsEffectivelyEnabled,
                ToolTip.GetTip(item) as string,
                (item.Command as UnavailableCommand)?.ToolTip))
            .ToList();
        top.Close();
        return items;
    }

    [Test]
    public async Task WithEveryItemOfTheSpecInOrder()
    {
        var items = await ReadItems();

        await Assert.That(string.Join(", ", items.Select(i => i.AutomationId)))
            .IsEqualTo(string.Join(", ", ExpectedItems));
    }

    [Test]
    public async Task WithACommandBoundToEveryItem()
    {
        var items = await ReadItems();

        await Assert.That(items.Where(i => !i.HasCommand).Select(i => i.AutomationId)).IsEmpty();
    }

    [Test]
    public async Task WithStubsDisabledAndNamingTheirFeature()
    {
        var stubs = (await ReadItems()).Where(i => i.IsStub).ToList();

        // Built so far: Exit (F06); Settings, Run first-run wizard, the Game items, Open log folder, About (F08); Refresh
        // (F14); Auto-sort load order, Clean up mod list (F15); Add from archive, Add folder (F16); Add by ID/URL,
        // Download queue (F13); Open Workshop browser (F19); Check for mod updates, Update all, Sync all unknown (F18);
        // Check for QMM updates (F22).
        await Assert.That(stubs.Count).IsEqualTo(ExpectedItems.Length - 20);
        await Assert.That(stubs.Where(i => i.IsEnabled).Select(i => i.AutomationId)).IsEmpty();
        await Assert.That(stubs.Where(i => i.ToolTip != i.StubToolTip).Select(i => i.AutomationId)).IsEmpty();
    }

    [Test]
    [Arguments("Menu.File.Exit")]
    [Arguments("Menu.File.Settings")]
    [Arguments("Menu.File.FirstRunWizard")]
    [Arguments("Menu.Game.LaunchGame")]
    [Arguments("Menu.Game.OpenModsFolder")]
    [Arguments("Menu.Game.OpenGameDataFolder")]
    [Arguments("Menu.Help.OpenLogFolder")]
    [Arguments("Menu.Help.About")]
    [Arguments("Menu.Mods.Refresh")]
    [Arguments("Menu.Mods.AddFromArchive")]
    [Arguments("Menu.Mods.AddFolder")]
    [Arguments("Menu.Mods.AddById")]
    [Arguments("Menu.Mods.DownloadQueue")]
    [Arguments("Menu.Mods.CheckForModUpdates")]
    [Arguments("Menu.Mods.UpdateAll")]
    [Arguments("Menu.Mods.SyncAllUnknown")]
    [Arguments("Menu.Help.CheckForQmmUpdates")]
    public async Task WithBuiltItemsEnabled(string automationId)
    {
        var item = (await ReadItems()).Single(i => i.AutomationId == automationId);

        await Assert.That(item.IsEnabled).IsTrue();
        await Assert.That(item.IsStub).IsFalse();
    }
}