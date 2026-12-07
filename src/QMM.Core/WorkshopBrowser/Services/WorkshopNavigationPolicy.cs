using QMM.Core.Workshop.Abstractions;
using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Core.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopNavigationPolicy" />: http(s) pages on <c>steamcommunity.com</c> (or <c>www.</c>) and the
/// blank page load; other http(s) pages open in the system browser; every other scheme is blocked.
/// </summary>
public sealed class WorkshopNavigationPolicy : IWorkshopNavigationPolicy
{
    private readonly IWorkshopUrls _urls;

    public WorkshopNavigationPolicy(IWorkshopUrls urls)
    {
        ArgumentNullException.ThrowIfNull(urls);
        _urls = urls;
    }

    /// <inheritdoc />
    public NavigationDecision Decide(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        return !uri.IsAbsoluteUri
            ? NavigationDecision.Block
            : string.Equals(uri.AbsoluteUri, "about:blank", StringComparison.OrdinalIgnoreCase)
            ? NavigationDecision.Load
            : uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp
            ? NavigationDecision.Block
            : _urls.IsSteamCommunityHost(uri)
            ? NavigationDecision.Load
            : NavigationDecision.OpenExternally;
    }
}