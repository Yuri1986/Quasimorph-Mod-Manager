namespace QMM.App.WorkshopBrowser.Models;

/// <summary>
/// No web view engine can be used.
/// </summary>
/// <param name="Reason">Why none can be used.</param>
public sealed record WebViewEngineUnavailable(string Reason) : WebViewEngineStatus;