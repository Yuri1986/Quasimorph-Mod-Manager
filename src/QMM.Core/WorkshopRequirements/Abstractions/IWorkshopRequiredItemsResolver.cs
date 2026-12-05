using QMM.Core.WorkshopRequirements.Models;

namespace QMM.Core.WorkshopRequirements.Abstractions;

/// <summary>
/// Reads the required items of several Workshop items, one page at a time with a pause between pages.
/// </summary>
public interface IWorkshopRequiredItemsResolver
{
    /// <summary>
    /// Reads the pages of <paramref name="ids" /> in order (each ID once). After Steam's first "too many requests"
    /// answer, and past <see cref="WorkshopRequirementsOptions.MaxPagesPerCheck" /> pages, the remaining items are
    /// returned unknown without a request.
    /// </summary>
    /// <returns>One lookup per distinct ID, in the order given.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<IReadOnlyList<WorkshopRequiredItemsLookup>> ResolveAsync(
        IReadOnlyList<ulong> ids,
        CancellationToken cancellationToken = default);
}