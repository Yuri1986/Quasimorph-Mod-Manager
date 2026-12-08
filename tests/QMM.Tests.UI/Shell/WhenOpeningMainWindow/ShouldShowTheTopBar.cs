using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Shell.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Shell.WhenOpeningMainWindow;

/// <summary>
/// Spec "Top bar": Mod list ▾, Add mod ▾, Workshop, Updates, Settings and More ▾, with a working command behind every item.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowTheTopBar
{
    private static readonly string[] ExpectedButtons =
        ["TopBar.ModList", "TopBar.AddMod", "TopBar.Workshop", "TopBar.Updates", "TopBar.Settings", "TopBar.More"];

    private static readonly string[] ExpectedAddModItems =
        ["TopBar.AddMod.Workshop", "TopBar.AddMod.ById", "TopBar.AddMod.FromArchive", "TopBar.AddMod.FromFolder"];

    private static readonly string[] ExpectedMoreItems =
    [
        "More.UpdateAll", "More.SyncAllUnknown", "More.CleanUpModList", "More.BackUpAllMods", "More.OpenModsFolder",
        "More.OpenGameDataFolder", "More.OpenLogFolder", "More.CheckForQmmUpdates", "More.About", "More.RemoveQmm", "More.Exit",
    ];

    private readonly HeadlessSession _session;

    public ShouldShowTheTopBar(HeadlessSession session)
    {
        _session = session;
    }

    private sealed record ItemState(string AutomationId, bool HasCommand, bool IsEnabled);

    private sealed record TopBarState(List<string> Buttons, List<ItemState> AddMod, List<ItemState> More);

    private Task<TopBarState> ReadTopBar() => _session.Dispatch(() =>
    {
        var window = new MainWindow { DataContext = new MainWindowViewModelBuilder().Build() };
        window.Show();
        var buttons = window.GetVisualDescendants()
            .OfType<Button>()
            .Where(button => AutomationProperties.GetAutomationId(button)?.StartsWith("TopBar.", StringComparison.Ordinal) == true)
            .ToList();
        var result = new TopBarState(
            [.. buttons.Select(button => AutomationProperties.GetAutomationId(button)!)],
            OpenAndReadItems(buttons.Single(button => AutomationProperties.GetAutomationId(button) == "TopBar.AddMod")),
            OpenAndReadItems(buttons.Single(button => AutomationProperties.GetAutomationId(button) == "TopBar.More")));
        window.Close();
        return result;
    });

    // Items are only enabled or disabled by their command once the flyout is open.
    private static List<ItemState> OpenAndReadItems(Button button)
    {
        var flyout = (MenuFlyout)button.Flyout!;
        flyout.ShowAt(button);
        Dispatcher.UIThread.RunJobs();
        var items = flyout.Items.OfType<MenuItem>()
            .Select(item => new ItemState(
                AutomationProperties.GetAutomationId(item) ?? string.Empty,
                item.Command is not null,
                item.IsEffectivelyEnabled))
            .ToList();
        flyout.Hide();
        return items;
    }

    [Test]
    public async Task WithItsButtonsInOrder()
    {
        var topBar = await ReadTopBar();

        await Assert.That(string.Join(", ", topBar.Buttons)).IsEqualTo(string.Join(", ", ExpectedButtons));
    }

    [Test]
    public async Task WithTheAddModItemsInOrder()
    {
        var topBar = await ReadTopBar();

        await Assert.That(string.Join(", ", topBar.AddMod.Select(item => item.AutomationId)))
            .IsEqualTo(string.Join(", ", ExpectedAddModItems));
    }

    [Test]
    public async Task WithTheMoreItemsInOrder()
    {
        var topBar = await ReadTopBar();

        await Assert.That(string.Join(", ", topBar.More.Select(item => item.AutomationId)))
            .IsEqualTo(string.Join(", ", ExpectedMoreItems));
    }

    [Test]
    public async Task WithEveryItemBuiltAndEnabled()
    {
        var topBar = await ReadTopBar();
        var items = topBar.AddMod.Concat(topBar.More).ToList();

        await Assert.That(items.Where(item => !item.HasCommand || !item.IsEnabled).Select(item => item.AutomationId))
            .IsEmpty();
    }
}