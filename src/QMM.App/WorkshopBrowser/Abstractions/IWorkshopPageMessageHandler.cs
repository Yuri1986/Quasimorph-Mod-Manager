namespace QMM.App.WorkshopBrowser.Abstractions;

/// <summary>
/// Reads a message the Workshop page posted (the URL watcher and the page script, F20) and tells the browser what it
/// asks for, after the navigation restriction to <c>steamcommunity.com</c>.
/// </summary>
public interface IWorkshopPageMessageHandler
{
    /// <summary>
    /// Handles one message; one the browser doesn't know, or with an address it doesn't load, does nothing.
    /// </summary>
    /// <param name="body">The message's body, as the web view received it.</param>
    /// <param name="sink">The browser that does what the message asks.</param>
    void Handle(string? body, IWorkshopPageMessageSink sink);
}