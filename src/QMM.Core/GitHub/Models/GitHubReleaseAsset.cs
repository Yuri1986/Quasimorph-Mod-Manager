using System.Text.Json.Serialization;

namespace QMM.Core.GitHub.Models;

/// <summary>
/// A file attached to a GitHub release.
/// </summary>
/// <param name="Name">The file name, for example <c>MyMod-1.4.2.zip</c>.</param>
/// <param name="BrowserDownloadUrl">Where it is downloaded from (GitHub redirects to its file host).</param>
/// <param name="Size">Its size in bytes.</param>
public sealed record GitHubReleaseAsset(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("browser_download_url")] Uri BrowserDownloadUrl,
    [property: JsonPropertyName("size")] long Size);
