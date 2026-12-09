using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

using QMM.App.SelfUpdate.Abstractions;
using QMM.Core.Versioning.Abstractions;

using Velopack.Sources;

namespace QMM.App.SelfUpdate.Services;

/// <summary>
/// Velopack's GitHub source, choosing the releases an update channel offers (ADR 0013). Velopack's own
/// <see cref="GithubSource" /> reads only the ten newest releases and, with pre-releases, every one of their feeds, so
/// a run of developer builds would push the newest release candidate or stable release out of sight. This source reads
/// one page of 100 releases (drafts left out), keeps those the channel finds eligible, and hands
/// Velopack only the <see cref="Candidates" /> highest by SemVer, whose feeds it then reads as usual. Downloads work as
/// in <see cref="GithubSource" />. Afterwards <see cref="FoundNoOfferedRelease" /> tells an empty channel apart from
/// one with nothing newer. Created per request by <see cref="VelopackUpdateSourceFactory" />.
/// </summary>
public sealed class ChannelGithubSource : GithubSource, IChannelReleaseSource
{
    /// <summary>
    /// How many releases are listed in one request: GitHub's maximum page size.
    /// </summary>
    public const int PageSize = 100;

    /// <summary>
    /// How many of the highest offered releases Velopack reads the feed of.
    /// </summary>
    public const int Candidates = 3;

    private readonly Func<IEnumerable<string>, IReadOnlyList<string>> _eligible;
    private readonly ISemanticVersionComparer _versions;

    /// <summary>Creates the service.</summary>
    /// <param name="repoUrl">The repository's address, <c>https://github.com/owner/name</c>.</param>
    /// <param name="accessToken">The stored GitHub token, or <see langword="null" /> for anonymous requests.</param>
    /// <param name="eligible">The tags among the listed ones that the update channel may offer.</param>
    /// <param name="versions">Orders the tags.</param>
    /// <param name="downloader">Velopack's HTTP client; <see langword="null" /> for its default.</param>
    public ChannelGithubSource(
        string repoUrl,
        string? accessToken,
        Func<IEnumerable<string>, IReadOnlyList<string>> eligible,
        ISemanticVersionComparer versions,
        IFileDownloader? downloader = null)
        : base(repoUrl, accessToken, prerelease: true, downloader)
    {
        ArgumentNullException.ThrowIfNull(eligible);
        ArgumentNullException.ThrowIfNull(versions);
        _eligible = eligible;
        _versions = versions;
    }

    /// <inheritdoc />
    public bool FoundNoOfferedRelease { get; private set; }

    /// <inheritdoc />
    protected override async Task<GithubRelease[]> GetReleases(bool includePrereleases)
    {
        var uri = new Uri(
            GetApiBaseUrl(RepoUri),
            string.Create(CultureInfo.InvariantCulture, $"repos{RepoUri.AbsolutePath}/releases?per_page={PageSize}&page=1"));
        var json = await Downloader.DownloadString(uri.ToString(), GetRequestHeaders("application/vnd.github.v3+json"));
        var listed = JsonSerializer.Deserialize<List<ListedRelease>>(json) ?? [];
        var published = listed.Where(release => !release.Draft && release.PublishedAt is not null && release.TagName is not null).ToList();
        var eligible = _eligible(published.Select(release => release.TagName!)).ToHashSet(StringComparer.Ordinal);
        var offered = published.Where(release => eligible.Contains(release.TagName!)
            // A tag that isn't a version can't be ordered (a comparer answering 0 for it would be inconsistent).
            && _versions.TryCompare(release.TagName!, release.TagName!, out _)).ToList();
        FoundNoOfferedRelease = offered.Count == 0;
        offered.Sort((left, right) => _versions.TryCompare(right.TagName!, left.TagName!, out var result) ? result : 0);
        return [.. offered.Take(Candidates).Select(release => new GithubRelease
        {
            Name = release.Name,
            Prerelease = release.Prerelease,
            PublishedAt = release.PublishedAt,
            Assets = [.. release.Assets.Select(asset => new GithubReleaseAsset
            {
                Url = asset.Url,
                BrowserDownloadUrl = asset.BrowserDownloadUrl,
                Name = asset.Name,
                ContentType = asset.ContentType,
            })],
        })];
    }

    // GitHub's release, with the tag that Velopack's GithubRelease leaves out.
    private sealed record ListedRelease(
        [property: JsonPropertyName("tag_name")] string? TagName,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("draft")] bool Draft,
        [property: JsonPropertyName("prerelease")] bool Prerelease,
        [property: JsonPropertyName("published_at")] DateTime? PublishedAt,
        [property: JsonPropertyName("assets")] IReadOnlyList<ListedAsset> Assets);

    private sealed record ListedAsset(
        [property: JsonPropertyName("url")] string? Url,
        [property: JsonPropertyName("browser_download_url")] string? BrowserDownloadUrl,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("content_type")] string? ContentType);
}