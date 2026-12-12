using QMM.Core.GitHub.Services;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.Workshop.Services;

namespace QMM.Tests.Unit.Library.WhenLinkingModPages;

/// <summary>
/// The details panel's Source page: the Workshop page (in a browser or in Steam) or the GitHub repository; manual mods
/// have none.
/// </summary>
public class ForEverySource
{
    private readonly ModPageLinks _links = new(new WorkshopAddresses(), new GitHubUrls());

    [Test]
    public async Task AWorkshopMod_HasAWebPageAndASteamPage()
    {
        var source = new WorkshopModSource(3348894966);

        await Assert.That(_links.WebPage(source)!.AbsoluteUri)
            .IsEqualTo("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966");
        await Assert.That(_links.SteamClientPage(source)!.OriginalString)
            .IsEqualTo("steam://url/CommunityFilePage/3348894966");
    }

    [Test]
    public async Task AGitHubMod_HasItsRepositoryPage_AndNoSteamPage()
    {
        var source = new GitHubModSource("NBKRedSpy", "QM_SortToTabs", "*.zip", "v1.0.0", null, IncludePrerelease: false);

        await Assert.That(_links.WebPage(source)!.AbsoluteUri).IsEqualTo("https://github.com/NBKRedSpy/QM_SortToTabs");
        await Assert.That(_links.SteamClientPage(source)).IsNull();
    }

    [Test]
    public async Task AGitHubMod_HasItsReleasesPage()
    {
        var source = new GitHubModSource("NBKRedSpy", "QM_SortToTabs", "*.zip", "v1.0.0", null, IncludePrerelease: false);

        await Assert.That(_links.GitHubReleasesPage(source).AbsoluteUri).IsEqualTo("https://github.com/NBKRedSpy/QM_SortToTabs/releases");
    }

    [Test]
    public async Task APinnedGitHubMod_HasItsReleasePage_WithTheTagEscaped()
    {
        var source = new GitHubModSource("NBKRedSpy", "QM_SortToTabs", "*.zip", "release/v1 beta", null, IncludePrerelease: false, Pinned: true);

        await Assert.That(_links.GitHubReleasesPage(source).AbsoluteUri)
            .IsEqualTo("https://github.com/NBKRedSpy/QM_SortToTabs/releases/tag/release/v1%20beta");
    }

    [Test]
    public async Task ARelease_HasItsPage_WithTheTagEscaped()
    {
        await Assert.That(_links.GitHubReleasePage("owner", "repo", "release/v1 beta").AbsoluteUri)
            .IsEqualTo("https://github.com/owner/repo/releases/tag/release/v1%20beta");
    }

    [Test]
    public async Task ARepository_HasItsPage()
    {
        await Assert.That(_links.GitHubRepositoryPage("owner", "repo").AbsoluteUri).IsEqualTo("https://github.com/owner/repo");
    }

    [Test]
    public async Task AManualMod_HasNoPage()
    {
        await Assert.That(_links.WebPage(new ManualModSource())).IsNull();
        await Assert.That(_links.SteamClientPage(new ManualModSource())).IsNull();
    }
}