using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;

using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.Time.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Library.WhenShowingUpdates;

/// <summary>
/// A newer version that isn't installed yet marks its row with the Update badge, in the Active and the Inactive list
/// alike; a pinned mod with a newer version shows no badge (only the details panel's Status names it).
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldMarkOnlyUpdatesThatCanBeInstalled
{
    private static readonly DateTimeOffset Baseline = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly HeadlessSession _session;
    private readonly LibraryFixture _fixture = new();

    public ShouldMarkOnlyUpdatesThatCanBeInstalled(HeadlessSession session)
    {
        _session = session;
    }

    private InstalledMod WorkshopMod(ulong id, string folder, bool pinned)
    {
        var source = new WorkshopModSource(id, pinned);
        return _fixture.Mod(folder, folder, source, state: new ModStateEntry(folder, folder, folder, source, Baseline, FakeClock.DefaultStart));
    }

    private MainWindowViewModelBuilder Builder()
    {
        var builder = new MainWindowViewModelBuilder().UseLibrary(LibraryFixture.Snapshot(
            [
                WorkshopMod(1000001, "ActiveNewer", pinned: false),
                WorkshopMod(1000002, "ActivePinned", pinned: true),
                WorkshopMod(1000003, "ActiveCurrent", pinned: false),
                WorkshopMod(1000004, "InactiveNewer", pinned: false),
                WorkshopMod(1000005, "InactivePinned", pinned: true),
            ],
            new ModLoadOrder(
                ["ActiveNewer", "ActivePinned", "ActiveCurrent", "InactiveNewer", "InactivePinned"],
                ["InactiveNewer", "InactivePinned"])));
        var newer = new RemoteModVersion(RemoteModVersionKind.Available, Baseline.AddDays(1));
        var current = new RemoteModVersion(RemoteModVersionKind.Available, Baseline);
        builder.UpdateStatuses.Apply(new ModUpdateCheckResult(
            [],
            new Dictionary<string, RemoteModVersion>
            {
                ["ActiveNewer"] = newer,
                ["ActivePinned"] = newer,
                ["ActiveCurrent"] = current,
                ["InactiveNewer"] = newer,
                ["InactivePinned"] = newer,
            },
            [],
            new HashSet<string> { "ActiveNewer", "ActivePinned", "ActiveCurrent", "InactiveNewer", "InactivePinned" }));
        return builder;
    }

    [Test]
    public async Task OnlyUnpinnedModsWithANewerVersion_ShowTheUpdateBadge_InBothLists()
    {
        var (active, inactive) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync(Builder());
            LibraryWindow.Settle(library.Window);
            var result = (Marked(library, "Library.Active.List"), Marked(library, "Library.Inactive.List"));
            library.Window.Close();
            return result;
        });

        await Assert.That(active).IsEquivalentTo(["Library.Mod.ActiveNewer"]);
        await Assert.That(inactive).IsEquivalentTo(["Library.Mod.InactiveNewer"]);
    }

    private static List<string> Marked(LibraryWindow library, string listAutomationId) =>
        [.. library.Find<ListBox>(listAutomationId).GetVisualDescendants()
            .OfType<Border>()
            .Where(badge => AutomationProperties.GetAutomationId(badge) == "Library.Mod.UpdateBadge" && badge.IsEffectivelyVisible)
            .Select(badge => AutomationProperties.GetAutomationId(badge.FindAncestorOfType<ListBoxItem>()!)!)];
}