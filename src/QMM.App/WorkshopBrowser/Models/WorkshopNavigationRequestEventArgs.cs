namespace QMM.App.WorkshopBrowser.Models;

/// <summary>
/// A navigation the web view is about to start, or a page's request to open a new window. Set
/// <see cref="Cancel" /> to stop it (for a new window: so no window opens).
/// </summary>
public sealed class WorkshopNavigationRequestEventArgs : EventArgs
{
    public WorkshopNavigationRequestEventArgs(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        Uri = uri;
    }

    /// <summary>
    /// The address the page wants to go to.
    /// </summary>
    public Uri Uri { get; }

    /// <summary>
    /// Whether the navigation (or the new window) is stopped.
    /// </summary>
    public bool Cancel { get; set; }
}