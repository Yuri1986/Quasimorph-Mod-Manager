namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// The details QMM uses of one Workshop item.
/// </summary>
/// <param name="Id">The Workshop ID.</param>
/// <param name="Title">The item's title.</param>
/// <param name="TimeUpdated">When the item was last updated (UTC).</param>
/// <param name="FileSize">The size of the item's content in bytes.</param>
/// <param name="ConsumerAppId">The app the item belongs to.</param>
/// <param name="PreviewUrl">The preview image, if any.</param>
public sealed record WorkshopItemDetails(
    ulong Id,
    string Title,
    DateTimeOffset TimeUpdated,
    long FileSize,
    uint ConsumerAppId,
    Uri? PreviewUrl);