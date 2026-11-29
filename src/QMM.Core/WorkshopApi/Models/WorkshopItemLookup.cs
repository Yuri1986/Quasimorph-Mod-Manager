namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// The answer for one requested item.
/// </summary>
/// <param name="Id">The requested Workshop ID.</param>
/// <param name="Status">Whether the item can be used.</param>
/// <param name="SteamResult">Steam's per-item <c>result</c> code (1 = OK, 9 = not found, 0 = missing from the answer).</param>
/// <param name="Details">The details, only when <paramref name="Status" /> is <see cref="WorkshopItemStatus.Ok" />.</param>
/// <param name="ConsumerAppId">The app Steam reported, also for <see cref="WorkshopItemStatus.WrongApp" />.</param>
public sealed record WorkshopItemLookup(
    ulong Id,
    WorkshopItemStatus Status,
    int SteamResult,
    WorkshopItemDetails? Details,
    uint? ConsumerAppId);