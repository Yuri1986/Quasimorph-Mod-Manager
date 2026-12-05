using QMM.Core.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.Abstractions;

/// <summary>
/// Spec "Required items": after a mod is added, offers to queue the items its Workshop page requires that aren't
/// installed or queued.
/// </summary>
public interface IRequiredItemsOffer
{
    /// <summary>
    /// Asks whether to queue the entries of <paramref name="required" /> that aren't installed or queued, and queues
    /// them if the user agrees. Asks nothing when every required item is installed or queued.
    /// </summary>
    /// <param name="neededBy">The titles of the added mods that need the items, for the question.</param>
    /// <param name="required">The added mods' required items.</param>
    /// <param name="cancellationToken">Cancels the add.</param>
    /// <returns>A short notice of what was queued, or <see langword="null" /> when nothing was asked or the user
    /// declined.</returns>
    Task<string?> OfferAsync(
        IReadOnlyList<string> neededBy,
        IReadOnlyList<WorkshopRequiredItem> required,
        CancellationToken cancellationToken = default);
}