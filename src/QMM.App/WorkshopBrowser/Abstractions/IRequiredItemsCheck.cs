using QMM.Core.Queue.Models;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.Abstractions;

/// <summary>
/// Spec "Required items": after Workshop items were queued, finds their required items (from pages already seen in
/// the browser, else by reading their Workshop pages over HTTP) and makes one <see cref="IRequiredItemsOffer" />.
/// </summary>
public interface IRequiredItemsCheck
{
    /// <summary>
    /// Checks <paramref name="added" /> and offers the missing required items.
    /// </summary>
    /// <param name="added">The Workshop entries just queued.</param>
    /// <param name="known">Required items already known per item (from the browser's pages); those items aren't fetched.</param>
    /// <param name="cancellationToken">Stops reading pages.</param>
    /// <returns>A short notice (what was queued, or which items couldn't be checked), or <see langword="null" />.</returns>
    Task<string?> CheckAsync(
        IReadOnlyList<QueueEntry> added,
        IReadOnlyDictionary<ulong, IReadOnlyList<WorkshopRequiredItem>>? known = null,
        CancellationToken cancellationToken = default);
}