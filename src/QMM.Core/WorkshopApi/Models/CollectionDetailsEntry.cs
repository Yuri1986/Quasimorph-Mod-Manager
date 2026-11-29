using System.Text.Json.Serialization;

namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// One <c>collectiondetails</c> entry.
/// </summary>
public sealed class CollectionDetailsEntry
{
    /// <summary>
    /// The requested Workshop ID.
    /// </summary>
    [JsonPropertyName("publishedfileid")]
    public ulong PublishedFileId { get; init; }

    /// <summary>
    /// The per-item result (1 = OK).
    /// </summary>
    [JsonPropertyName("result")]
    public int Result { get; init; }

    /// <summary>
    /// The children; absent when the ID isn't a collection.
    /// </summary>
    [JsonPropertyName("children")]
    public IReadOnlyList<CollectionChildEntry>? Children { get; init; }
}