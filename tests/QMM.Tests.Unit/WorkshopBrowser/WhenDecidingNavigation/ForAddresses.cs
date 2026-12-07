using QMM.Core.Http.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenDecidingNavigation;

/// <summary>
/// Spec "Workshop browser", navigation restriction: only <c>steamcommunity.com</c> loads; other links open in the
/// system browser.
/// </summary>
public class ForAddresses
{
    private readonly WorkshopNavigationPolicy _policy = new(new WorkshopUrls(new QueryStringReader()));

    [Test]
    [Arguments("https://steamcommunity.com/app/2059170/workshop/", NavigationDecision.Load)]
    [Arguments("http://steamcommunity.com/sharedfiles/filedetails/?id=3348894966", NavigationDecision.Load)]
    [Arguments("https://www.steamcommunity.com/workshop/browse/?appid=2059170", NavigationDecision.Load)]
    [Arguments("https://STEAMCOMMUNITY.COM/", NavigationDecision.Load)]
    [Arguments("about:blank", NavigationDecision.Load)]
    [Arguments("https://store.steampowered.com/app/2059170/", NavigationDecision.OpenExternally)]
    [Arguments("https://github.com/owner/repo", NavigationDecision.OpenExternally)]
    [Arguments("https://steamcommunity.com.example.com/", NavigationDecision.OpenExternally)]
    [Arguments("https://evilsteamcommunity.com/", NavigationDecision.OpenExternally)]
    [Arguments("https://cdn.steamcommunity.com/file.zip", NavigationDecision.OpenExternally)]
    [Arguments("steam://url/CommunityFilePage/3348894966", NavigationDecision.Block)]
    [Arguments("javascript:alert(1)", NavigationDecision.Block)]
    [Arguments("file:///etc/passwd", NavigationDecision.Block)]
    [Arguments("data:text/html,hello", NavigationDecision.Block)]
    public async Task OnlySteamCommunityLoads(string url, NavigationDecision decision)
    {
        await Assert.That(_policy.Decide(new Uri(url))).IsEqualTo(decision);
    }

    [Test]
    public async Task ARelativeAddress_IsBlocked()
    {
        await Assert.That(_policy.Decide(new Uri("/workshop/", UriKind.Relative))).IsEqualTo(NavigationDecision.Block);
    }
}