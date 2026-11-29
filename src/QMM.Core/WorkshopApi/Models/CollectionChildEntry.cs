using System.Text.Json.Serialization;

namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// One child of a collection.
/// </summary>
public sealed class CollectionChildEntry
{
    /// <summary>
    /// <c>filetype</c> of a nested collection.
    /// </summary>
    public const int CollectionFileType = 2;

    /// <summary>
    /// The child's Workshop ID.
    /// </summary>
    [JsonPropertyName("publishedfileid")]
    public ulong PublishedFileId { get; init; }

    /// <summary>
    /// The child's file type (0 = item, 2 = collection).
    /// </summary>
    [JsonPropertyName("filetype")]
    public int FileType { get; init; }
}