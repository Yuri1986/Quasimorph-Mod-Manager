namespace QMM.App.WorkshopBrowser.Models;

/// <summary>
/// A navigation the web view finished.
/// </summary>
public sealed class WorkshopNavigatedEventArgs : EventArgs
{
    public WorkshopNavigatedEventArgs(Uri? uri, bool isSuccess)
    {
        Uri = uri;
        IsSuccess = isSuccess;
    }

    /// <summary>
    /// The address that was loaded, when the engine reports one.
    /// </summary>
    public Uri? Uri { get; }

    /// <summary>
    /// Whether the page loaded.
    /// </summary>
    public bool IsSuccess { get; }
}