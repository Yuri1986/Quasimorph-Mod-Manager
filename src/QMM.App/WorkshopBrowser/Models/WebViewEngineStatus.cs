namespace QMM.App.WorkshopBrowser.Models;

/// <summary>
/// Whether a web view engine is installed for the Workshop browser: <see cref="WebViewEngineAvailable" /> or
/// <see cref="WebViewEngineUnavailable" /> as <see cref="Abstractions.IWebViewEngineProbe" /> finds it, and
/// <see cref="WebViewEngineAvailable" /> or <see cref="WebViewEngineMissing" /> as
/// <see cref="Abstractions.IWebViewEngineCheck" /> answers it; no other case.
/// </summary>
public abstract record WebViewEngineStatus
{
    // Only the three cases in this assembly derive from it.
    private protected WebViewEngineStatus()
    {
    }
}