using System.Globalization;
using System.Text.Json.Serialization;

using QMM.Core.Library.Models;

namespace QMM.Core.Queue.Models;

/// <summary>
/// One item in the download queue (<c>&lt;AppData&gt;/queue.json</c>).
/// </summary>
/// <param name="Source">The item, as it will be recorded in state once installed (<c>workshop</c> or <c>github</c>).</param>
/// <param name="Title">The title Steam reported when the item was added; empty when it couldn't be read.</param>
/// <param name="TimeUpdated">The item's <c>time_updated</c> when it was added, or <see langword="null" />.</param>
/// <param name="AddedAt">When the item was added (UTC).</param>
/// <param name="Error">Why the last download or install failed; <see langword="null" /> while it is queued.</param>
/// <param name="AssetName">For a GitHub entry: the release file chosen when it was added (or "Source code" for the
/// repository's source archive); <see langword="null" /> otherwise.</param>
public sealed record QueueEntry(
    ModSource Source,
    string Title,
    DateTimeOffset? TimeUpdated,
    DateTimeOffset AddedAt,
    string? Error = null,
    string? AssetName = null)
{
    /// <summary>
    /// Identifies the item: two entries with the same key are the same item (<c>workshop:&lt;id&gt;</c>).
    /// </summary>
    [JsonIgnore]
    public string Key => Source switch
    {
        WorkshopModSource workshop => string.Create(CultureInfo.InvariantCulture, $"workshop:{workshop.WorkshopId}"),
        GitHubModSource gitHub => $"github:{gitHub.Owner}/{gitHub.Repo}".ToUpperInvariant(),
        _ => Source.ToString(),
    };

    /// <summary>
    /// The Workshop ID, for a Workshop item.
    /// </summary>
    [JsonIgnore]
    public ulong? WorkshopId => (Source as WorkshopModSource)?.WorkshopId;

    /// <summary>
    /// The title to show: <see cref="Title" />, or "Workshop item &lt;id&gt;" when Steam gave none.
    /// </summary>
    [JsonIgnore]
    public string DisplayTitle => !string.IsNullOrWhiteSpace(Title)
        ? Title
        : WorkshopId is { } id
            ? string.Create(CultureInfo.InvariantCulture, $"Workshop item {id}")
            : Key;
}