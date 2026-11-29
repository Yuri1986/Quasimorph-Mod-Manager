using System.Text.Json.Serialization;

namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// The body of a <c>GetCollectionDetails</c> answer.
/// </summary>
public sealed class CollectionDetailsResponse
{
    /// <summary>
    /// The result of the whole request (1 = OK).
    /// </summary>
    [JsonPropertyName("result")]
    public int Result { get; init; }

    /// <summary>
    /// One entry per requested ID.
    /// </summary>
    [JsonPropertyName("collectiondetails")]
    public IReadOnlyList<CollectionDetailsEntry>? CollectionDetails { get; init; }
}