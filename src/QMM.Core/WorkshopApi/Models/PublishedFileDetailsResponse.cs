using System.Text.Json.Serialization;

namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// The body of a <c>GetPublishedFileDetails</c> answer.
/// </summary>
public sealed class PublishedFileDetailsResponse
{
    /// <summary>
    /// The result of the whole request (1 = OK).
    /// </summary>
    [JsonPropertyName("result")]
    public int Result { get; init; }

    /// <summary>
    /// One entry per requested ID.
    /// </summary>
    [JsonPropertyName("publishedfiledetails")]
    public IReadOnlyList<PublishedFileDetailsEntry>? PublishedFileDetails { get; init; }
}