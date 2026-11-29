using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Core.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopNavigationPolicy" />: http(s) pages on <c>steamcommunity.com</c> (or <c>www.</c>) and the
/// blank page load; other http(s) pages open in the system browser; every other scheme is blocked.
/// </summary>
public sealed class WorkshopNavigationPolicy : IWorkshopNavigationPolicy
{
    /// <inheritdoc />
    public NavigationDecision Decide(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (!uri.IsAbsoluteUri)
        {
            return NavigationDecision.Block;
        }

        if (string.Equals(uri.AbsoluteUri, "about:blank", StringComparison.OrdinalIgnoreCase))
        {
            return NavigationDecision.Load;
        }

        if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
        {
            return NavigationDecision.Block;
        }

        var host = uri.Host;
        return string.Equals(host, WorkshopBrowserAddresses.SteamCommunityHost, StringComparison.OrdinalIgnoreCase)
            || string.Equals(host, "www." + WorkshopBrowserAddresses.SteamCommunityHost, StringComparison.OrdinalIgnoreCase)
            ? NavigationDecision.Load
            : NavigationDecision.OpenExternally;
    }
}