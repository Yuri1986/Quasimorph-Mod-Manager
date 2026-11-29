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
          const outer = (el, max) => el ? cut(el.outerHTML.replace(/\s+/g, ' '), max) : '(none)';
          const up = (el, levels) => { while (el && levels-- > 0 && el.parentElement) { el = el.parentElement; } return el; };
          const link = document.querySelector('a[href*="filedetails/?id="]');
          let heading = null;
          for (const el of document.querySelectorAll('div, h1, h2, h3, h4, span')) {
            if (el.children.length <= 2 && /^required items$/i.test((el.textContent || '').trim())) { heading = el; break; }
          }
          return [
            'item links: ' + document.querySelectorAll('a[href*="filedetails/?id="]').length,
            'first item link, 3 levels up: ' + outer(up(link, 3), 2500),
            '.workshopItem: ' + document.querySelectorAll('.workshopItem').length
              + ', [data-publishedfileid]: ' + document.querySelectorAll('[data-publishedfileid]').length
              + ', .Panel: ' + document.querySelectorAll('.Panel').length,
            'install steam: ' + outer(document.querySelector('[class*="installsteam"]'), 600),
            'subscribe: ' + outer(document.querySelector('#SubscribeItemBtn, .game_area_purchase_game, [class*="subscribe"]'), 1500),
            'required heading, 2 levels up: ' + outer(up(heading, 2), 3000),
            'required containers: ' + outer(document.querySelector('#RequiredItems, .requiredItemsContainer, .requiredItems'), 300),
          ].join('\n');
        }
        """;

    private readonly WorkshopScriptPage _page = new("chromium");

    [Test]
    [Arguments("browse")]
    [Arguments("hub")]
    [Arguments("detail")]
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