namespace QMM.App.WorkshopBrowser.Abstractions;

/// <summary>
/// What the Workshop browser does for its pages besides showing them (spec "Workshop browser", "In-page badges"): the
/// page's messages (Add, "– Queued", Required items, History API changes), the toolbar's "Add to queue", and links to
/// other sites, which open in the system browser. It remembers the required items of the pages seen since the window
/// opened. Each browser keeps its own (register it as transient); call it on the UI thread.
/// </summary>
public interface IWorkshopPageActions
{
    /// <summary>
    /// Raised on the UI thread when <see cref="IsBusy" /> changes.
    /// </summary>
    event EventHandler? IsBusyChanged;

    /// <summary>
    /// Whether an Add is running or waiting.
    /// </summary>
    bool IsBusy { get; }

    /// <summary>
    /// Does what a message the page posted asks; the work it starts is not awaited, and its failure is logged.
    /// </summary>
    /// <param name="body">The message's body, as the web view received it.</param>
    /// <param name="page">The window's page, told what the message did.</param>
    void Handle(string? body, IWorkshopBrowserPage page);

    /// <summary>
    /// Adds Workshop item <paramref name="id" /> after the Adds before it (the toolbar's "Add to queue").
    /// </summary>
    /// <param name="id">The item.</param>
    /// <param name="url">The page it was added from, or <see langword="null" />.</param>
    /// <param name="page">The window's page, shown what the Add did unless the window closed meanwhile.</param>
    /// <returns>The Add; a failed one faults its task.</returns>
    Task AddAsync(ulong id, Uri? url, IWorkshopBrowserPage page);

    /// <summary>
    /// Opens <paramref name="uri" /> in the system browser (a link to another site); the work is not awaited, and its
    /// failure is logged.
    /// </summary>
    /// <param name="uri">The page.</param>
    /// <param name="page">The window's page, shown what happened.</param>
    void OpenExternally(Uri uri, IWorkshopBrowserPage page);

    /// <summary>
    /// The window closed: forgets the pages' required items. An Add that came in before keeps the ones it came with,
    /// and doesn't show its notice in the next window.
    /// </summary>
    void Forget();
}