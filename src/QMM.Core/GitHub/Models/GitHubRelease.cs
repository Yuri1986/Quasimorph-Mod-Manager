using System.Text.Json.Serialization;

namespace QMM.Core.GitHub.Models;

/// <summary>
/// A GitHub release, as the REST API returns it (only the fields QMM uses).
/// </summary>
/// <param name="TagName">The release's tag.</param>
/// <param name="Name">The release's title; may be empty.</param>
/// <param name="Draft">Whether it is a draft (never installed).</param>
/// <param name="Prerelease">Whether it is a pre-release.</param>
/// <param name="PublishedAt">When it was published (UTC); <see langword="null" /> for a draft.</param>
/// <param name="HtmlUrl">The release page.</param>
/// <param name="ZipballUrl">The repository's source archive at the tag.</param>
/// <param name="Assets">The attached files.</param>
public sealed record GitHubRelease(
    [property: JsonPropertyName("tag_name")] string TagName,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("draft")] bool Draft,
    [property: JsonPropertyName("prerelease")] bool Prerelease,
    [property: JsonPropertyName("published_at")] DateTimeOffset? PublishedAt,
    [property: JsonPropertyName("html_url")] Uri? HtmlUrl,
    [property: JsonPropertyName("zipball_url")] Uri? ZipballUrl,
    [property: JsonPropertyName("assets")] IReadOnlyList<GitHubReleaseAsset> Assets)
{
    /// <summary>
    /// The release notes (Markdown or plain text); may be empty.
    /// </summary>
    [JsonPropertyName("body")]
    public string? Body { get; init; }
}