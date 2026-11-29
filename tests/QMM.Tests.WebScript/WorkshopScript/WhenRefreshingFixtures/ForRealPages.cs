using QMM.Core.WorkshopBrowser.Models;
using QMM.Tests.WebScript.Support.Services;

namespace QMM.Tests.WebScript.WorkshopScript.WhenRefreshingFixtures;

/// <summary>
/// Prints the parts of the real Steam pages the script depends on (tiles, Subscribe, "Install Steam", Required
/// items) to the test output, before the script runs, so the fixtures can be compared with or refreshed from them
/// without saving whole pages. Runs with the weekly markup check; it only fails when a page doesn't load.
/// </summary>
[Category("Live")]
[Category("SteamMarkup")]
public class ForRealPages : IAsyncDisposable
{
    private const string ItemWithRequiredItems = "https://steamcommunity.com/sharedfiles/filedetails/?id=3842888790";

    // Finds the markup around the first item link and the "Required items" heading, trimmed to a readable length.
    private const string DumpScript = """
        () => {
          const cut = (html, max) => html && html.length > max ? html.slice(0, max) + ' …[cut]' : html;
          const outer = (el, max) => el ? cut(el.outerHTML.replace(/\s+/g, ' ').replace(/<svg.*?<\/svg>/g, '<svg/>'), max) : '(none)';
          const up = (el, levels) => { while (el && levels-- > 0 && el.parentElement) { el = el.parentElement; } return el; };
          const ownText = el => [...el.childNodes].filter(n => n.nodeType === 3).map(n => n.textContent).join('').trim();
          const byText = pattern => [...document.querySelectorAll('body *')].find(el => pattern.test(ownText(el)));
          const own = (location.search.match(/[?&]id=(\d+)/) || [])[1];
          const links = [...document.querySelectorAll('a[href*="filedetails/?id="]')];
          const other = links.filter(a => !own || !a.href.includes('id=' + own));
          return [
            'item links: ' + links.length + ', to other items: ' + other.length,
            'first links to other items: ' + other.slice(0, 8).map(a => a.getAttribute('href')).join(' | '),
            'first item link, 3 levels up: ' + outer(up(other[0], 3), 2500),
            '.workshopItem: ' + document.querySelectorAll('.workshopItem').length
              + ', [data-publishedfileid]: ' + document.querySelectorAll('[data-publishedfileid]').length
              + ', .Panel: ' + document.querySelectorAll('.Panel').length
              + ', #RequiredItems: ' + document.querySelectorAll('#RequiredItems').length
              + ', .game_area_purchase_game: ' + document.querySelectorAll('.game_area_purchase_game').length,
            'install steam: ' + outer(document.querySelector('a[href*="store.steampowered.com/about"]'), 600),
            'subscribe text, 3 levels up: ' + outer(up(byText(/^subscribe$/i), 3), 2500),
            'required text, 3 levels up: ' + outer(up(byText(/^required items$/i), 3), 3500),
          ].join('\n');
        }
        """;

    private readonly WorkshopScriptPage _page = new("chromium");

    [Test]
    [Arguments("browse")]
    [Arguments("hub")]
    [Arguments("detail")]
    [Arguments("detail-2")]
    [Arguments("detail-3")]
    [Arguments("detail-4")]
    [Arguments("detail-5")]
    [Arguments("detail-6")]
    public async Task PrintsTheMarkupTheScriptUses(string page)
    {
        var url = page switch
        {
            "browse" => WorkshopBrowserAddresses.BrowseAll.AbsoluteUri,
            "hub" => WorkshopBrowserAddresses.Hub.AbsoluteUri,
            _ => ItemWithRequiredItems,
        };

        var dump = await _page.DumpAsync(url, DumpScript);
        Console.WriteLine($"===== {page}: {url}{Environment.NewLine}{dump}");

        await Assert.That(dump).IsNotEmpty();
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return _page.DisposeAsync();
    }
}