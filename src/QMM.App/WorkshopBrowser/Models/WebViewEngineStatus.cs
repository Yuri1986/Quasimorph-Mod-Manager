namespace QMM.App.WorkshopBrowser.Models;

/// <summary>
/// Whether a web view engine is installed for the Workshop browser: <see cref="WebViewEngineAvailable" /> or
/// <see cref="WebViewEngineUnavailable" />, the only two cases.
/// </summary>
public abstract record WebViewEngineStatus
{
    // Only the two cases in this assembly derive from it.
    private protected WebViewEngineStatus()
    {
    }
}