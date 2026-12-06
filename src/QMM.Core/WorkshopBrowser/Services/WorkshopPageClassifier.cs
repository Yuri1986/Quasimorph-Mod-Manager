using System.Globalization;
using System.Text.RegularExpressions;

using QMM.Core.WorkshopApi.Models;
using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Core.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopPageClassifier" /> by path and query only. Paths are compared without case and without a
/// trailing slash; the ID is the first <c>id=</c> parameter with 6 to 12 ASCII digits.
/// </summary>
public sealed partial class WorkshopPageClassifier : IWorkshopPageClassifier
{
    private static readonly string AppId = WorkshopApiOptions.QuasimorphAppId.ToString(CultureInfo.InvariantCulture);

    private static readonly string[] DetailPaths = ["sharedfiles/filedetails", "workshop/filedetails"];

    /// <inheritdoc />
    public WorkshopPage Classify(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (!uri.IsAbsoluteUri
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            || !IsSteamCommunity(uri.Host))
        {
            return new WorkshopPage(WorkshopPageMode.Other, null);
        }

        var path = uri.AbsolutePath.Trim('/');
        var query = Query(uri);
        var mode = DetailPaths.Contains(path, StringComparer.OrdinalIgnoreCase)
            ? WorkshopPageMode.Detail
            : string.Equals(path, "workshop/browse", StringComparison.OrdinalIgnoreCase)
                && query.Any(pair => IsParameter(pair, "appid") && pair.Value == AppId)
            ? WorkshopPageMode.Browse
            : string.Equals(path, $"app/{AppId}/workshop", StringComparison.OrdinalIgnoreCase)
            ? WorkshopPageMode.Hub
            : WorkshopPageMode.Other;
        var id = query
            .Where(pair => IsParameter(pair, "id"))
            .Select(pair => Id().IsMatch(pair.Value)
                && ulong.TryParse(pair.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
                ? value
                : (ulong?)null)
            .FirstOrDefault();
        return new WorkshopPage(mode, id);
    }

    private static bool IsSteamCommunity(string host) =>
        string.Equals(host, WorkshopBrowserAddresses.SteamCommunityHost, StringComparison.OrdinalIgnoreCase)
        || string.Equals(host, "www." + WorkshopBrowserAddresses.SteamCommunityHost, StringComparison.OrdinalIgnoreCase);

    private static bool IsParameter(KeyValuePair<string, string> pair, string name) =>
        string.Equals(pair.Key, name, StringComparison.OrdinalIgnoreCase);

    private static List<KeyValuePair<string, string>> Query(Uri uri) =>
        [.. uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .Select(parts => new KeyValuePair<string, string>(
                Uri.UnescapeDataString(parts[0]),
                parts.Length == 2 ? Uri.UnescapeDataString(parts[1]) : string.Empty))];

    [GeneratedRegex("^[0-9]{6,12}$", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Id();
}