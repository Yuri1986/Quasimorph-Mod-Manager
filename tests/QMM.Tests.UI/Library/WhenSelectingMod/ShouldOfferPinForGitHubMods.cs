using Avalonia.Controls;

using QMM.Core.Library.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Library.WhenSelectingMod;

/// <summary>
/// Issue #131: the details panel shows a GitHub mod's installed release and offers Unpin for a pinned one (and Pin for
/// one that follows releases); the bound button runs the pin workflow.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldOfferPinForGitHubMods
{
    private static readonly GitHubModSource Source = new("NBKRedSpy", "QM_ExtraDeployChecks", "*.zip", "v1.5.5", null, false);

    private readonly HeadlessSession _session;
    private readonly LibraryFixture _fixture = new();

    public ShouldOfferPinForGitHubMods(HeadlessSession session)
    {
        _session = session;
    }

    private MainWindowViewModelBuilder Builder() => new MainWindowViewModelBuilder().UseLibrary(
        LibraryFixture.Snapshot(
        [
            _fixture.Mod("Pinned", "Pinned", Source with { Pinned = true }),
            _fixture.Mod("Following", "Following", Source),
        ]));

    [Test]
    public async Task UnpinForAPinnedMod_WithItsTag()
    {
        var (version, unpinVisible, pinVisible, calls) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync(Builder());
            var viewModel = library.ViewModel.Library;
            viewModel.Inactive.Select([viewModel.Mods.Single(row => row.Folder == "Pinned")]);
            LibraryWindow.Settle(library.Window);

            var unpin = library.Find<Button>("Details.Unpin");
            var result = (
                library.Find<TextBlock>("Details.Version").Text,
                unpin.IsEffectivelyVisible,
                library.Find<Button>("Details.Pin").IsEffectivelyVisible,
                (IReadOnlyList<string>)[]);
            // Raising Click alone doesn't run a button's command; the bound command is what Click runs.
            unpin.Command!.Execute(unpin.CommandParameter);
            LibraryWindow.Settle(library.Window);
            result.Item4 = [.. library.Builder.PinWorkflow.Calls];
            library.Window.Close();
            return result;
        });

        await Assert.That(version).IsEqualTo("v1.5.5 · Pinned");
        await Assert.That(unpinVisible).IsTrue();
        await Assert.That(pinVisible).IsFalse();
        await Assert.That(calls).IsEquivalentTo(["Unpin:Pinned"]);
    }

    [Test]
    public async Task PinForAModThatFollowsReleases()
    {
        var (version, unpinVisible, pinVisible) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync(Builder());
            var viewModel = library.ViewModel.Library;
            viewModel.Inactive.Select([viewModel.Mods.Single(row => row.Folder == "Following")]);
            LibraryWindow.Settle(library.Window);

            var result = (
                library.Find<TextBlock>("Details.Version").Text,
                library.Find<Button>("Details.Unpin").IsEffectivelyVisible,
                library.Find<Button>("Details.Pin").IsEffectivelyVisible);
            library.Window.Close();
            return result;
        });

        await Assert.That(version).IsEqualTo("v1.5.5 · Up to date");
        await Assert.That(unpinVisible).IsFalse();
        await Assert.That(pinVisible).IsTrue();
    }
}