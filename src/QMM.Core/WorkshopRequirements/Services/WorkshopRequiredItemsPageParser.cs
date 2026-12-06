using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopRequirements.Abstractions;
using QMM.Core.WorkshopRequirements.Models;

namespace QMM.Core.WorkshopRequirements.Services;

/// <summary>
/// <see cref="IWorkshopRequiredItemsPageParser" /> with regular expressions: the container's opening tag, its matching
/// closing tag (counting nested tags of the same name), then every item link inside it.
/// </summary>
public sealed partial class WorkshopRequiredItemsPageParser : IWorkshopRequiredItemsPageParser
{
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

        // A tag of another name is skipped one character at a time, so a same-name tag that starts inside it (in
        // broken markup) is still found, as a search for the name alone would find it.
        while (AnyTag().Match(html, position) is { Success: true } tag)
        {
            if (!string.Equals(tag.Groups["name"].Value, name, StringComparison.OrdinalIgnoreCase))
            {
                position = tag.Index + 1;
                continue;
            }

            depth += tag.Groups["close"].Success ? -1 : 1;
            if (depth == 0)
            {
                return html[start..tag.Index];
            }

            position = tag.Index + tag.Length;
        }

        return html[start..];
    }

    private static List<WorkshopRequiredItem> ItemsIn(string body, ulong ownId)
    {
        var items = new List<WorkshopRequiredItem>();
        var seen = new HashSet<ulong> { ownId };
        foreach (Match link in ItemLink().Matches(body))
        {
            if (ulong.TryParse(link.Groups["id"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var required)
                && seen.Add(required))
            {
                var title = WebUtility.HtmlDecode(Tags().Replace(link.Groups["inner"].Value, " "));
                items.Add(new WorkshopRequiredItem(required, Spaces().Replace(title, " ").Trim()));
            }
        }

        return items;
    }

    [GeneratedRegex(
        """<(?<tag>[a-z][a-z0-9]*)\b[^>]*?(?:\bid\s*=\s*["']RequiredItems["']|\bclass\s*=\s*["'][^"']*\brequiredItems(?:Container)?\b[^"']*["'])[^>]*>""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        1000)]
    private static partial Regex ContainerTag();

    [GeneratedRegex(
        """<a\b[^>]*\bhref\s*=\s*["'][^"']*filedetails/?\?(?:[^"']*&(?:amp;)?)?id=(?<id>\d{1,20})[^"']*["'][^>]*>(?<inner>.*?)</a\s*>""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline,
        1000)]
    private static partial Regex ItemLink();

    [GeneratedRegex(
        """\bid\s*=\s*["']SubscribeItemBtn["']|\bclass\s*=\s*["'][^"']*\bworkshopItemDetailsHeader\b""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        1000)]
    private static partial Regex DetailPageMarker();

    [GeneratedRegex(
        @"<(?<close>/)?(?<name>[a-z][a-z0-9]*)\b[^>]*>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        1000)]
    private static partial Regex AnyTag();

    [GeneratedRegex("<[^>]*>", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Spaces();
}