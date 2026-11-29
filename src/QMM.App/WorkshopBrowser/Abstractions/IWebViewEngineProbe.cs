using QMM.App.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.Abstractions;

/// <summary>
/// Finds out whether a web view engine is installed (WebView2 on Windows; WPE WebKit or WebKitGTK on Linux).
/// </summary>
public interface IWebViewEngineProbe
{
    /// <summary>
    /// Checks the engines the web view can use on this OS.
    /// </summary>
    WebViewEngineStatus Probe();
}