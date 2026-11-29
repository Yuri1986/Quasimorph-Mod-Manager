namespace QMM.App.WorkshopBrowser.Models;

/// <summary>
/// A navigation the web view finished.
/// </summary>
public sealed class WorkshopNavigatedEventArgs(Uri? uri, bool isSuccess) : EventArgs
{
    /// <summary>
    /// The address that was loaded, when the engine reports one.
    /// </summary>
    public Uri? Uri { get; } = uri;

    /// <summary>
    /// Whether the page loaded.
    /// </summary>
    public bool IsSuccess { get; } = isSuccess;
}