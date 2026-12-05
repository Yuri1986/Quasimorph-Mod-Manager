using System.Text.Json.Serialization;

using QMM.Core.WorkshopApi.Services;

namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// The fields QMM reads of one <c>publishedfiledetails</c> entry. Steam sends 64-bit numbers as strings.
/// </summary>
public sealed class PublishedFileDetailsEntry
{
    /// <summary>
    /// The Workshop ID.
    /// </summary>
    [JsonPropertyName("publishedfileid")]
    public ulong PublishedFileId { get; init; }

    /// <summary>
    /// The per-item result (1 = OK, 9 = not found).
    /// </summary>
    [JsonPropertyName("result")]
    public int Result { get; init; }

    /// <summary>
    /// The item's title.
    /// </summary>
    [JsonPropertyName("title")]
    public string? Title { get; init; }

    /// <summary>
    /// Last update, in Unix seconds.
    /// </summary>
    [JsonPropertyName("time_updated")]
    public long TimeUpdated { get; init; }

    /// <summary>
    /// Content size in bytes.
    /// </summary>
    [JsonPropertyName("file_size")]
    public long FileSize { get; init; }

    /// <summary>
    /// The app the item belongs to.
    /// </summary>
    [JsonPropertyName("consumer_app_id")]
    public uint? ConsumerAppId { get; init; }

    /// <summary>
    /// The preview image URL.
    /// </summary>
    [JsonPropertyName("preview_url")]
    public string? PreviewUrl { get; init; }

    /// <summary>
    /// Whether Steam banned the item (<c>banned: 1</c>). A banned item still answers <c>result: 1</c>, unlike a deleted
    /// one (<c>result: 9</c>).
    /// </summary>
    [JsonPropertyName("banned")]
    [JsonConverter(typeof(SteamFlagJsonConverter))]
    public bool Banned { get; init; }

    /// <summary>
    /// Why Steam banned the item, when it says.
    /// </summary>
    [JsonPropertyName("ban_reason")]
    public string? BanReason { get; init; }
}