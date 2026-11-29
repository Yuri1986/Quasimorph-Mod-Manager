namespace QMM.App.WorkshopBrowser.Models;

/// <summary>
/// Whether a web view engine is installed for the Workshop browser.
/// </summary>
/// <param name="IsAvailable">Whether one is installed.</param>
/// <param name="Engine">The engine that will be used ("WebView2 120.0", "WebKitGtk 2.44.0"), when one is installed.</param>
/// <param name="Reason">Why none can be used, when none is installed.</param>
public sealed record WebViewEngineStatus(bool IsAvailable, string? Engine, string? Reason);