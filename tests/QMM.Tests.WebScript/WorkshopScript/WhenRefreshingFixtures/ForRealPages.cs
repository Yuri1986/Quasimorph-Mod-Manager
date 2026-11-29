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

    // For Steam's React detail page: scrolls to the end, then reports the buttons, the elements whose text mentions
    // Required items, Subscribe or dependencies, links to other items, and where the required IDs appear in scripts.
    private const string ReactDetailScript = """
        async () => {
          window.scrollTo(0, document.body.scrollHeight);
          await new Promise(r => setTimeout(r, 8000));
          const cut = (html, max) => html && html.length > max ? html.slice(0, max) + ' …[cut]' : html;
          const outer = (el, max) => el ? cut(el.outerHTML.replace(/\s+/g, ' ').replace(/<svg.*?<\/svg>/g, '<svg/>'), max) : '(none)';
          const own = (location.search.match(/[?&]id=(\d+)/) || [])[1];
          const leaves = pattern => [...document.querySelectorAll('body *')]
            .filter(el => pattern.test(el.textContent) && ![...el.children].some(c => pattern.test(c.textContent)));
          const other = [...document.querySelectorAll('a[href*="id="]')].filter(a => own && !a.href.includes(own));
          const ids = ['3732022272', '3776322157', '3782563603'];
          const inScripts = [...document.scripts].map(s => s.textContent).filter(t => ids.some(id => t.includes(id)));
          const inAttrs = [...document.querySelectorAll('*')].filter(el => [...el.attributes].some(a => ids.some(id => a.value.includes(id))));
          return [
            'react variant: ' + (document.querySelectorAll('.game_area_purchase_game, #RequiredItems').length === 0),
            'buttons: ' + [...document.querySelectorAll('button, [role=button]')].slice(0, 25).map(b => outer(b, 200)).join('\n  '),
            'required/dependency text: ' + leaves(/required|dependenc/i).slice(0, 6).map(el => outer(el.parentElement && el.parentElement.parentElement || el, 1500)).join('\n  '),
            'subscribe text: ' + leaves(/subscribe/i).slice(0, 6).map(el => outer(el.parentElement || el, 800)).join('\n  '),
            'links with other ids: ' + other.slice(0, 10).map(a => outer(a, 300)).join('\n  '),
            'required ids in scripts: ' + inScripts.length + ' ' + inScripts.map(t => { const i = t.indexOf(ids[0]); return cut(t.slice(Math.max(0, i - 600), i + 600), 1300); }).join('\n  '),
            'required ids in attributes: ' + inAttrs.slice(0, 5).map(el => outer(el, 600)).join('\n  '),
            'body text: ' + cut(document.body.innerText.replace(/\s+/g, ' '), 3000),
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

    [Test]
    public async Task PrintsTheReactDetailPage()
    {
        var dump = string.Empty;
        for (var attempt = 1; attempt <= 6 && !dump.StartsWith("react variant: true", StringComparison.Ordinal); attempt++)
        {
            dump = await _page.DumpAsync(ItemWithRequiredItems, ReactDetailScript, TimeSpan.FromSeconds(2));
            Console.WriteLine($"===== react detail, attempt {attempt}{Environment.NewLine}{dump}");
        }

        await Assert.That(dump).IsNotEmpty();
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return _page.DisposeAsync();
    }
}