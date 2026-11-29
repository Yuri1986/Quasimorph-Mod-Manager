namespace QMM.Core.WorkshopBrowser.Models;

/// <summary>
/// What the Workshop browser does with a navigation (spec "Workshop browser", navigation restriction).
/// </summary>
public enum NavigationDecision
{
    /// <summary>
    /// Load it in the browser (a <c>steamcommunity.com</c> page).
    /// </summary>
    Load,

    /// <summary>
    /// Cancel it and open it in the system browser (any other web page).
    /// </summary>
    OpenExternally,

    /// <summary>
    /// Cancel it (anything that isn't a web page, such as <c>steam:</c> or <c>javascript:</c> links).
    /// </summary>
    Block,
}