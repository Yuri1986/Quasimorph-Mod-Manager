using System.Globalization;

using QMM.Core.Workshop.Abstractions;
using QMM.Core.WorkshopApi.Models;
using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Core.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopPageClassifier" /> by path and query only. Paths are compared without case and without a
/// trailing slash; the ID is the first <c>id=</c> parameter with 6 to 12 ASCII digits
/// (<see cref="IWorkshopUrls.TryGetPageItemId" />).
/// </summary>
public sealed class WorkshopPageClassifier : IWorkshopPageClassifier
{
    private static readonly string AppId = WorkshopApiOptions.QuasimorphAppId.ToString(CultureInfo.InvariantCulture);

    private readonly IWorkshopUrls _urls;

    public WorkshopPageClassifier(IWorkshopUrls urls)
    {
        ArgumentNullException.ThrowIfNull(urls);
        _urls = urls;
    }

    /// <inheritdoc />
    public WorkshopPage Classify(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (!uri.IsAbsoluteUri
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            || !_urls.IsSteamCommunityHost(uri))
        {
            return new WorkshopPage(WorkshopPageMode.Other, null);
        }

        var path = uri.AbsolutePath.Trim('/');
        var query = Query(uri);
        var mode = _urls.IsDetailPath(uri)
            ? WorkshopPageMode.Detail
            : string.Equals(path, "workshop/browse", StringComparison.OrdinalIgnoreCase)
                && query.Any(pair => IsParameter(pair, "appid") && pair.Value == AppId)
            ? WorkshopPageMode.Browse
            : string.Equals(path, $"app/{AppId}/workshop", StringComparison.OrdinalIgnoreCase)
            ? WorkshopPageMode.Hub
            : WorkshopPageMode.Other;
        return new WorkshopPage(mode, _urls.TryGetPageItemId(uri, out var id) ? id : null);
    }

    private static bool IsParameter(KeyValuePair<string, string> pair, string name) =>
        string.Equals(pair.Key, name, StringComparison.OrdinalIgnoreCase);

    private static List<KeyValuePair<string, string>> Query(Uri uri) =>
        [.. uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .Select(parts => new KeyValuePair<string, string>(
                Uri.UnescapeDataString(parts[0]),
                parts.Length == 2 ? Uri.UnescapeDataString(parts[1]) : string.Empty))];
}