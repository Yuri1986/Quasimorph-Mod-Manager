namespace QMM.Core.WorkshopBrowser.Models;

/// <summary>
/// One entry of a detail page's "Required items": another Workshop item the mod needs.
/// </summary>
/// <param name="Id">The required item's Workshop ID.</param>
/// <param name="Title">Its title as the page shows it, for display only; empty when the page gave none.</param>
public sealed record WorkshopRequiredItem(ulong Id, string Title);