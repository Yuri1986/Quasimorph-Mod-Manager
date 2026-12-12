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

namespace QMM.Tests.UI.Library.WhenSelectingMod;

/// <summary>
/// A Workshop mod can be pinned to its installed copy: the details panel offers "Pin this version" and Unpin, and a
/// pinned mod with a newer version names it only in the details panel's Status: no row badge, no update banner.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldOfferPinForWorkshopMods
{
    private static readonly DateTimeOffset Baseline = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly HeadlessSession _session;
    private readonly LibraryFixture _fixture = new();

    public ShouldOfferPinForWorkshopMods(HeadlessSession session)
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
        var builder = new MainWindowViewModelBuilder().UseLibrary(
            LibraryFixture.Snapshot([WorkshopMod(1000001, "Pinned", pinned: true), WorkshopMod(1000002, "Following", pinned: false)]));
        var newer = new RemoteModVersion(RemoteModVersionKind.Available, Baseline.AddDays(1));
        builder.UpdateStatuses.Apply(new ModUpdateCheckResult(
            [],
            new Dictionary<string, RemoteModVersion> { ["Pinned"] = newer, ["Following"] = newer },
            [],
            new HashSet<string> { "Pinned", "Following" }));
        return builder;
    }

    [Test]
    public async Task APinnedModWithANewerVersion_ShowsItOnlyInTheStatus_AndOffersUnpin()
    {
        var (version, unpinVisible, pinVisible, bannerVisible, rowBadge, calls) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync(Builder());
            var viewModel = library.ViewModel.Library;
            var row = viewModel.Mods.Single(row => row.Folder == "Pinned");
            viewModel.Inactive.Select([row]);
            LibraryWindow.Settle(library.Window);

            var unpin = library.Find<Button>("Details.Unpin");
            var result = (
                library.Find<TextBlock>("Details.Status").Text,
                unpin.IsEffectivelyVisible,
                library.Find<Button>("Details.Pin").IsEffectivelyVisible,
                library.Find<Border>("Details.UpdateBanner").IsEffectivelyVisible,
                row.CanUpdate || library.Find<ListBox>("Library.Inactive.List").GetVisualDescendants().OfType<Border>()
                    .Any(badge => AutomationProperties.GetAutomationId(badge) == "Library.Mod.UpdateBadge" && badge.IsEffectivelyVisible
                        && AutomationProperties.GetAutomationId(badge.FindAncestorOfType<ListBoxItem>()!) == row.AutomationId),
                (IReadOnlyList<string>)[]);
            unpin.Command!.Execute(unpin.CommandParameter);
            LibraryWindow.Settle(library.Window);
            result.Item6 = [.. library.Builder.PinWorkflow.Calls];
            library.Window.Close();
            return result;
        });

        await Assert.That(version).IsEqualTo("Pinned · newer version on the Workshop");
        await Assert.That(unpinVisible).IsTrue();
        await Assert.That(pinVisible).IsFalse();
        await Assert.That(bannerVisible).IsFalse();
        await Assert.That(rowBadge).IsFalse();
        await Assert.That(calls).IsEquivalentTo(["Unpin:Pinned"]);
    }

    [Test]
    public async Task AnUnpinnedMod_OffersPinThisVersion()
    {
        var (pinText, pinVisible, bannerVisible, calls) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync(Builder());
            var viewModel = library.ViewModel.Library;
            viewModel.Inactive.Select([viewModel.Mods.Single(row => row.Folder == "Following")]);
            LibraryWindow.Settle(library.Window);

            var pin = library.Find<Button>("Details.Pin");
            var result = (
                pin.Content as string,
                pin.IsEffectivelyVisible,
                library.Find<Border>("Details.UpdateBanner").IsEffectivelyVisible,
                (IReadOnlyList<string>)[]);
            pin.Command!.Execute(pin.CommandParameter);
            LibraryWindow.Settle(library.Window);
            result.Item4 = [.. library.Builder.PinWorkflow.Calls];
            library.Window.Close();
            return result;
        });

        await Assert.That(pinText).IsEqualTo("Pin this version");
        await Assert.That(pinVisible).IsTrue();
        await Assert.That(bannerVisible).IsTrue();
        await Assert.That(calls).IsEquivalentTo(["Pin:Following"]);
    }
}