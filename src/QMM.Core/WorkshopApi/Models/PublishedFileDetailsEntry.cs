using System.Text.Json.Serialization;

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
}