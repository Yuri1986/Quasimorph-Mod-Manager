namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// The answer for one requested item.
/// </summary>
/// <param name="Id">The requested Workshop ID.</param>
/// <param name="Status">Whether the item can be used.</param>
/// <param name="SteamResult">Steam's per-item <c>result</c> code (1 = OK, 9 = not found, 0 = missing from the answer).</param>
/// <param name="Details">The details, when <paramref name="Status" /> is <see cref="WorkshopItemStatus.Ok" /> or
/// <see cref="WorkshopItemStatus.Banned" />.</param>
/// <param name="ConsumerAppId">The app Steam reported, also for <see cref="WorkshopItemStatus.WrongApp" />.</param>
/// <param name="BanReason">For <see cref="WorkshopItemStatus.Banned" />: Steam's reason, if it sent one.</param>
public sealed record WorkshopItemLookup(
    ulong Id,
    WorkshopItemStatus Status,
    int SteamResult,
    WorkshopItemDetails? Details,
    uint? ConsumerAppId,
    string? BanReason = null)
{
    /// <summary>
    /// The reason given for a banned item, after "It": "is banned on the Workshop".
    /// </summary>
    public const string BannedReason = "is banned on the Workshop";

    /// <summary>
    /// Why the item is banned, after "It": <see cref="BannedReason" /> with Steam's reason in brackets when it sent one.
    /// </summary>
    public string BannedDescription => string.IsNullOrWhiteSpace(BanReason)
        ? BannedReason
        : $"{BannedReason} (Steam: {BanReason.Trim()})";
}