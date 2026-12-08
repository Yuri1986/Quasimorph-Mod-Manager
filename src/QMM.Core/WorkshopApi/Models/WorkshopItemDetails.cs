namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// The details QMM uses of one Workshop item.
/// </summary>
/// <param name="Id">The Workshop ID.</param>
/// <param name="Title">The item's title.</param>
/// <param name="TimeUpdated">When the item was last updated (UTC).</param>
/// <param name="CreatorId">The author's SteamID64; <see langword="null" /> when Steam didn't send one.</param>
public sealed record WorkshopItemDetails(
    ulong Id,
    string Title,
    DateTimeOffset TimeUpdated,
    ulong? CreatorId = null);