namespace QMM.App.WorkshopBrowser.Models;

/// <summary>
/// No web view engine can be used, as <see cref="Abstractions.IWebViewEngineCheck" /> answers it: with what the
/// browser window shows instead of pages.
/// </summary>
/// <param name="Explanation">Why the browser can't show pages, what to install, and what keeps working.</param>
public sealed record WebViewEngineMissing(string Explanation) : WebViewEngineStatus;