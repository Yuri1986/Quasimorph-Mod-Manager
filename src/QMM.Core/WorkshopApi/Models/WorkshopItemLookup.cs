namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// The answer for one requested item.
/// </summary>
/// <param name="Id">The requested Workshop ID.</param>
/// <param name="Status">Whether the item can be used.</param>
/// <param name="Details">The details, when <paramref name="Status" /> is <see cref="WorkshopItemStatus.Ok" /> or
/// <see cref="WorkshopItemStatus.Banned" />.</param>
/// <param name="BanReason">For <see cref="WorkshopItemStatus.Banned" />: Steam's reason, if it sent one.</param>
public sealed record WorkshopItemLookup(
    ulong Id,
    WorkshopItemStatus Status,
    WorkshopItemDetails? Details,
    string? BanReason = null)
{
    /// <summary>
    /// The reason given for a banned item, after "It": "is banned on the Workshop".
    /// </summary>
    public const string BannedReason = "is banned on the Workshop";

    /// <summary>
    /// The reason given for an item of another game, after "It".
    /// </summary>
    public const string WrongAppReason = "isn't a Quasimorph item";

    /// <summary>
    /// The reason given for an item Steam doesn't return, after "It".
    /// </summary>
    public const string UnavailableReason = "isn't on the Workshop (removed, private or a wrong ID)";

    /// <summary>
    /// Why the item is banned, after "It": <see cref="BannedReason" /> with Steam's reason in brackets when it sent one.
    /// </summary>
    public string BannedDescription => string.IsNullOrWhiteSpace(BanReason)
        ? BannedReason
        : $"{BannedReason} (Steam: {BanReason.Trim()})";

    /// <summary>
    /// The details when Steam has the item for Quasimorph (<see cref="WorkshopItemStatus.Ok" /> with details), so it can
    /// be installed; else <see langword="null" />.
    /// </summary>
    public WorkshopItemDetails? InstallableDetails => Status == WorkshopItemStatus.Ok ? Details : null;

    /// <summary>
    /// Why the item can't be installed, after "It", when its status says so: <see cref="WrongAppReason" /> or
    /// <see cref="BannedDescription" />. <see langword="null" /> for any other status, where each caller gives its own
    /// reason for an item it didn't get.
    /// </summary>
    public string? RejectionReason => Status switch
    {
        WorkshopItemStatus.WrongApp => WrongAppReason,
        WorkshopItemStatus.Banned => BannedDescription,
        _ => null,
    };

    /// <summary>
    /// Why the item can't be installed, after "It": <see cref="RejectionReason" />, else
    /// <see cref="UnavailableReason" />.
    /// </summary>
    public string RejectionOrUnavailableReason => RejectionReason ?? UnavailableReason;
}