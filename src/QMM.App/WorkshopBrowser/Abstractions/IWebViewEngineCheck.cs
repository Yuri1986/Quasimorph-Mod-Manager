using QMM.App.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.Abstractions;

/// <summary>
/// Checks, when the Workshop browser opens, whether it can show pages: an installed web view engine, or the
/// explanation of what to install on this OS (spec "Required items and Linux").
/// </summary>
public interface IWebViewEngineCheck
{
    /// <summary>
    /// Checks the engines; a missing one is logged.
    /// </summary>
    /// <returns><see cref="WebViewEngineAvailable" /> or <see cref="WebViewEngineMissing" />.</returns>
    WebViewEngineStatus Check();
}