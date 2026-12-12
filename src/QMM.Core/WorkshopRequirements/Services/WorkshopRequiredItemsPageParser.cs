using System.Net;
using System.Text.RegularExpressions;

using QMM.Core.Workshop.Abstractions;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopRequirements.Abstractions;
using QMM.Core.WorkshopRequirements.Models;

namespace QMM.Core.WorkshopRequirements.Services;

/// <summary>
/// <see cref="IWorkshopRequiredItemsPageParser" /> with regular expressions: the container's opening tag, its matching
/// closing tag (counting nested tags of the same name), then every link inside it that <see cref="IWorkshopUrls" />
/// reads as an item page (<see cref="IWorkshopUrls.IsDetailPath" /> and <see cref="IWorkshopUrls.TryGetPageItemId" />),
/// the same rule as the page script's <c>itemIdOf</c>. A relative link is read against the item's own detail page, as
/// the script reads it against the page it runs on.
/// </summary>
public sealed partial class WorkshopRequiredItemsPageParser : IWorkshopRequiredItemsPageParser
{
    private readonly IWorkshopUrls _urls;
    private readonly IWorkshopAddresses _addresses;

    public WorkshopRequiredItemsPageParser(IWorkshopUrls urls, IWorkshopAddresses addresses)
    {
        ArgumentNullException.ThrowIfNull(urls);
        ArgumentNullException.ThrowIfNull(addresses);
        _urls = urls;
        _addresses = addresses;
    }

    /// <inheritdoc />
    public WorkshopRequiredItemsLookup Parse(ulong id, string html)
    {
        ArgumentNullException.ThrowIfNull(html);

        if (ContainerTag().Match(html) is { Success: true } open)
        {
            var body = InnerHtml(html, open);
            return WorkshopRequiredItemsLookup.Found(id, ItemsIn(body, id));
        }

        // Without the section, only a real detail page means "no required items". Steam's rate-limit page has no
        // detail markup, so a description that happens to mention "too many requests" doesn't count as one.
        return DetailPageMarker().IsMatch(html)
            ? WorkshopRequiredItemsLookup.Found(id, [])
            : html.Contains("too many requests", StringComparison.OrdinalIgnoreCase)
            ? WorkshopRequiredItemsLookup.RateLimited(id)
            : WorkshopRequiredItemsLookup.Unknown(id, "Steam's answer wasn't a Workshop detail page.");
    }

    private static string InnerHtml(string html, Match open)
    {
        var name = open.Groups["tag"].Value;
        var depth = 1;
        var start = open.Index + open.Length;
        var position = start;

        // The search finds tag names only and the closing '>' is looked for by hand, so the scan stays linear on a
        // page full of unclosed tags of another name.
        while (TagStart().Match(html, position) is { Success: true } tag)
        {
            var afterName = tag.Index + tag.Length;
            if (!string.Equals(tag.Groups["name"].Value, name, StringComparison.OrdinalIgnoreCase))
            {
                position = afterName;
                continue;
            }

            var end = html.IndexOf('>', afterName);
            if (end < 0)
            {
                // No later tag can close either.
                break;
            }

            depth += tag.Groups["close"].Success ? -1 : 1;
            if (depth == 0)
            {
                return html[start..tag.Index];
            }

            position = end + 1;
        }

        return html[start..];
    }

    private List<WorkshopRequiredItem> ItemsIn(string body, ulong ownId)
    {
        var items = new List<WorkshopRequiredItem>();
        var seen = new HashSet<ulong> { ownId };
        var page = _addresses.DetailPage(ownId);
        foreach (Match link in Link().Matches(body))
        {
            if (TryGetItemId(page, link.Groups["href"].Value, out var required) && seen.Add(required))
            {
                var title = WebUtility.HtmlDecode(Tags().Replace(link.Groups["inner"].Value, " "));
                items.Add(new WorkshopRequiredItem(required, Spaces().Replace(title, " ").Trim()));
            }
        }

        return items;
    }

    private bool TryGetItemId(Uri page, string href, out ulong id)
    {
        id = 0;
        return Uri.TryCreate(page, WebUtility.HtmlDecode(href), out var target)
            && _urls.IsDetailPath(target)
            && _urls.TryGetPageItemId(target, out id);
    }

    [GeneratedRegex(
        """<(?<tag>[a-z][a-z0-9]*)\b[^>]*?(?:\bid\s*=\s*["']RequiredItems["']|\bclass\s*=\s*["'][^"']*\brequiredItems(?:Container)?\b[^"']*["'])[^>]*>""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        1000)]
    private static partial Regex ContainerTag();

    [GeneratedRegex(
        """<a\b[^>]*\bhref\s*=\s*["'](?<href>[^"']*)["'][^>]*>(?<inner>.*?)</a\s*>""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline,
        1000)]
    private static partial Regex Link();

    [GeneratedRegex(
        """\bid\s*=\s*["']SubscribeItemBtn["']|\bclass\s*=\s*["'][^"']*\bworkshopItemDetailsHeader\b""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        1000)]
    private static partial Regex DetailPageMarker();

    [GeneratedRegex(
        @"<(?<close>/)?(?<name>[a-z][a-z0-9]*)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        1000)]
    private static partial Regex TagStart();

    [GeneratedRegex("<[^>]*>", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Spaces();
}