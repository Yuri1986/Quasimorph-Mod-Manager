using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Core.WorkshopBrowser.Abstractions;

/// <summary>
/// Decides where a navigation in the Workshop browser goes (spec "Workshop browser", navigation restriction): only
/// <c>steamcommunity.com</c> loads inside the browser.
/// </summary>
public interface IWorkshopNavigationPolicy
{
    /// <summary>
    /// What to do with a navigation to <paramref name="uri" />.
    /// </summary>
    NavigationDecision Decide(Uri uri);
}