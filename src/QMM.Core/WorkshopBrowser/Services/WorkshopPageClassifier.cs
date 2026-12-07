using System.Globalization;

using QMM.Core.Http.Abstractions;
using QMM.Core.Http.Models;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.WorkshopApi.Models;
using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Core.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopPageClassifier" /> by path and query only, for the game of <see cref="WorkshopApiOptions.AppId" />. Paths are compared without case and without a
/// trailing slash; the ID is the first <c>id=</c> parameter with 6 to 12 ASCII digits
/// (<see cref="IWorkshopUrls.TryGetPageItemId" />).
/// </summary>
public sealed class WorkshopPageClassifier : IWorkshopPageClassifier
{
    private readonly IWorkshopUrls _urls;
    private readonly IQueryStringReader _query;
    private readonly string _appId;

    public WorkshopPageClassifier(IWorkshopUrls urls, IQueryStringReader query, WorkshopApiOptions options)
    {
        ArgumentNullException.ThrowIfNull(urls);
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(options);
        _urls = urls;
        _query = query;
        _appId = options.AppId.ToString(CultureInfo.InvariantCulture);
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
        var query = _query.Read(uri);
        var mode = _urls.IsDetailPath(uri)
            ? WorkshopPageMode.Detail
            : string.Equals(path, "workshop/browse", StringComparison.OrdinalIgnoreCase)
                && query.Any(parameter => IsParameter(parameter, "appid") && parameter.Value == _appId)
            ? WorkshopPageMode.Browse
            : string.Equals(path, $"app/{_appId}/workshop", StringComparison.OrdinalIgnoreCase)
            ? WorkshopPageMode.Hub
            : WorkshopPageMode.Other;
        return new WorkshopPage(mode, _urls.TryGetPageItemId(uri, out var id) ? id : null);
    }

    private static bool IsParameter(QueryParameter parameter, string name) =>
        string.Equals(parameter.Name, name, StringComparison.OrdinalIgnoreCase);
}