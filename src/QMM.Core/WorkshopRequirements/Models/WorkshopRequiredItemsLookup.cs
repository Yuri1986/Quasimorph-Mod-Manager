using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Core.WorkshopRequirements.Models;

/// <summary>
/// The required items of one Workshop item, read from its detail page.
/// </summary>
/// <param name="Id">The item whose page was read.</param>
/// <param name="Status">Whether the list is known.</param>
/// <param name="Items">The required items, in page order, each once; empty unless <paramref name="Status" /> is
/// <see cref="WorkshopRequiredItemsStatus.Found" />.</param>
/// <param name="Error">Why the list is unknown, for the log.</param>
public sealed record WorkshopRequiredItemsLookup(
    ulong Id,
    WorkshopRequiredItemsStatus Status,
    IReadOnlyList<WorkshopRequiredItem> Items,
    string? Error = null)
{
    /// <summary>
    /// A page that was read.
    /// </summary>
    public static WorkshopRequiredItemsLookup Found(ulong id, IReadOnlyList<WorkshopRequiredItem> items) =>
        new(id, WorkshopRequiredItemsStatus.Found, items);

    /// <summary>
    /// A page Steam refused because of too many requests.
    /// </summary>
    public static WorkshopRequiredItemsLookup RateLimited(ulong id) =>
        new(id, WorkshopRequiredItemsStatus.RateLimited, [], "Steam is limiting requests (too many requests).");

    /// <summary>
    /// A page that couldn't be read.
    /// </summary>
    public static WorkshopRequiredItemsLookup Unknown(ulong id, string error) =>
        new(id, WorkshopRequiredItemsStatus.Unknown, [], error);
}