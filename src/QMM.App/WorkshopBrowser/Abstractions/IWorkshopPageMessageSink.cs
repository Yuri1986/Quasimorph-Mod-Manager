using QMM.Core.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.Abstractions;

/// <summary>
/// What a Workshop page's messages ask the browser to do, as <see cref="IWorkshopPageMessageHandler" /> dispatches
/// them. Called on the UI thread; the calls start their work and return.
/// </summary>
public interface IWorkshopPageMessageSink
{
    /// <summary>
    /// The page moved to <paramref name="url" /> through the History API, an address the browser loads.
    /// </summary>
    /// <param name="url">The page's new address.</param>
    void ShowPage(Uri url);

    /// <summary>
    /// A badge or the banner asked to add Workshop item <paramref name="id" />.
    /// </summary>
    /// <param name="id">The item.</param>
    /// <param name="page">The page it was added from, when the browser loads it; otherwise <see langword="null" />.</param>
    void Add(ulong id, Uri? page);

    /// <summary>
    /// A "– Queued" badge asked to take Workshop item <paramref name="id" /> off the queue.
    /// </summary>
    /// <param name="id">The item.</param>
    void Remove(ulong id);

    /// <summary>
    /// The page listed the required items of Workshop item <paramref name="id" />.
    /// </summary>
    /// <param name="id">The item.</param>
    /// <param name="items">Its required items.</param>
    void RememberRequired(ulong id, IReadOnlyList<WorkshopRequiredItem> items);
}