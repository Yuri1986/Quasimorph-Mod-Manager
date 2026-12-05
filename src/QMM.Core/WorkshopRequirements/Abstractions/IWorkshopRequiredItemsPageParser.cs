using QMM.Core.WorkshopRequirements.Models;

namespace QMM.Core.WorkshopRequirements.Abstractions;

/// <summary>
/// Reads the "Required items" of a Workshop detail page's HTML, with the same container selectors as
/// <c>workshop.js</c> (<c>#RequiredItems</c>, <c>.requiredItemsContainer</c>, <c>.requiredItems</c>).
/// </summary>
public interface IWorkshopRequiredItemsPageParser
{
    /// <summary>
    /// Parses the detail page of <paramref name="id" />. A detail page without the section has no required items;
    /// Steam's "too many requests" page is <see cref="WorkshopRequiredItemsStatus.RateLimited" />; any other page is
    /// <see cref="WorkshopRequiredItemsStatus.Unknown" />.
    /// </summary>
    WorkshopRequiredItemsLookup Parse(ulong id, string html);
}