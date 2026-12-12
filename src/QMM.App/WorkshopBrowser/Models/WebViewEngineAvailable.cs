namespace QMM.App.WorkshopBrowser.Models;

/// <summary>
/// A web view engine is installed.
/// </summary>
/// <param name="Engine">The engine that will be used ("WebView2 120.0", "WebKitGtk 2.44.0").</param>
public sealed record WebViewEngineAvailable(string Engine) : WebViewEngineStatus;