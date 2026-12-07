using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.Library.WhenShowingModDetails;

/// <summary>
/// The details panel's Source page: a menu with the browser and Steam for Workshop mods, a direct link for GitHub
/// mods, nothing for manual mods.
/// </summary>
public class ForSourcePage : ModDetailsTestBase
{
    [Test]
    public async Task AWorkshopMod_OffersTheBrowserAndSteam()
    {
        var details = CreateDetails();
        details.Show(AddRow(Fixture.Mod("W", "W", new WorkshopModSource(3348894966))));

        await details.OpenWebPageCommand.ExecuteAsync(null);
        await details.OpenSteamPageCommand.ExecuteAsync(null);

        await Assert.That(details.HasWebPage).IsTrue();
        await Assert.That(details.HasSteamPage).IsTrue();
        await Assert.That(details.HasDirectWebPage).IsFalse();
        await Assert.That(Pages.Opened.Select(page => page.OriginalString)).IsEquivalentTo(
            [
                "https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966",
                "steam://url/CommunityFilePage/3348894966",
            ]);
    }

    [Test]
    public async Task AGitHubMod_OpensItsRepositoryDirectly()
    {
        var details = CreateDetails();
        var source = new GitHubModSource("NBKRedSpy", "QM_SortToTabs", "*.zip", "v1.0.0", null, IncludePrerelease: false);
        details.Show(AddRow(Fixture.Mod("G", "G", source)));

        await details.OpenWebPageCommand.ExecuteAsync(null);
        await details.OpenSteamPageCommand.ExecuteAsync(null);

        await Assert.That(details.HasDirectWebPage).IsTrue();
        await Assert.That(details.HasSteamPage).IsFalse();
        await Assert.That(Pages.Opened.Select(page => page.AbsoluteUri))
            .IsEquivalentTo(["https://github.com/NBKRedSpy/QM_SortToTabs"]);
    }

    [Test]
    public async Task AManualMod_HasNone_ButOpensItsFolder()
    {
        var details = CreateDetails();
        var row = AddRow(Fixture.Mod("M", "M"));
        details.Show(row);

        await details.OpenWebPageCommand.ExecuteAsync(null);
        await details.OpenFolderCommand.ExecuteAsync(null);

        await Assert.That(details.HasWebPage).IsFalse();
        await Assert.That(details.HasSteamPage).IsFalse();
        await Assert.That(Pages.Opened).IsEmpty();
        await Assert.That(Folders.Opened).IsEquivalentTo([row.Mod.FolderPath]);
    }

    [Test]
    public async Task WithoutASelection_ShowsNothing_AndOpensNothing()
    {
        var details = CreateDetails();
        details.Show(AddRow(Fixture.Mod("W", "W", new WorkshopModSource(1))));
        details.Show(null);

        await details.OpenFolderCommand.ExecuteAsync(null);
        await details.OpenWebPageCommand.ExecuteAsync(null);

        await Assert.That(details.HasSelectedMod).IsFalse();
        await Assert.That(details.HasWebPage).IsFalse();
        await Assert.That(Folders.Opened).IsEmpty();
        await Assert.That(Pages.Opened).IsEmpty();
    }

    [Test]
    public async Task Remove_IsTheLibrarysRemoveOfTheSelection()
    {
        var details = CreateDetails();

        await Assert.That(details.RemoveSelectedCommand).IsSameReferenceAs(Host.RemoveSelectedCommand);
    }
}