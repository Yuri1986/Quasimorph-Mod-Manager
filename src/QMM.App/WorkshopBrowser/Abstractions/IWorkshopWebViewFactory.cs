namespace QMM.App.WorkshopBrowser.Abstractions;

/// <summary>
/// Creates the Workshop browser's web view, with its persistent profile in <c>&lt;AppData&gt;/webview/</c>.
/// </summary>
public interface IWorkshopWebViewFactory
{
    /// <summary>
    /// Creates a new web view. The caller disposes it.
    /// </summary>
    IWorkshopWebView Create();
}