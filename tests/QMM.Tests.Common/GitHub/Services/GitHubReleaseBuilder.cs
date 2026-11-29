using System.Text.Json;
using QMM.Core.GitHub.Models;

namespace QMM.Tests.Common.GitHub.Services;

/// <summary>
/// Builds a <see cref="GitHubRelease" /> and its REST API JSON for tests.
/// </summary>
public sealed class GitHubReleaseBuilder
{
    private readonly List<GitHubReleaseAsset> _assets = [];
    private string _tag = "v1.0.0";
    private DateTimeOffset? _publishedAt = new(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);
    private bool _draft;
    private bool _prerelease;
    private string _repository = "owner/repo";

    /// <summary>
    /// Sets the repository (<c>owner/repo</c>) used in the release's addresses.
    /// </summary>
    public GitHubReleaseBuilder Repository(string repository)
    {
        _repository = repository;
        return this;
    }

    /// <summary>
    /// Sets the tag.
    /// </summary>
    public GitHubReleaseBuilder Tag(string tag)
    {
        _tag = tag;
        return this;
    }

    /// <summary>
    /// Sets the publication time.
    /// </summary>
    public GitHubReleaseBuilder PublishedAt(DateTimeOffset? publishedAt)
    {
        _publishedAt = publishedAt;
        return this;
    }

    /// <summary>
    /// Marks the release as a draft.
    /// </summary>
    public GitHubReleaseBuilder Draft()
    {
        _draft = true;
        return this;
    }

    /// <summary>
    /// Marks the release as a pre-release.
    /// </summary>
    public GitHubReleaseBuilder Prerelease()
    {
        _prerelease = true;
        return this;
    }

    /// <summary>
    /// Attaches files with these names.
    /// </summary>
    public GitHubReleaseBuilder Assets(params string[] names)
    {
        foreach (var name in names)
        {
            _assets.Add(new GitHubReleaseAsset(
                name,
                new Uri($"https://github.com/{_repository}/releases/download/{_tag}/{name}"),
                1234));
        }

        return this;
    }

    /// <summary>
    /// The release.
    /// </summary>
    public GitHubRelease Build() => new(
        _tag,
        $"Release {_tag}",
        _draft,
        _prerelease,
        _draft ? null : _publishedAt,
        new Uri($"https://github.com/{_repository}/releases/tag/{_tag}"),
        new Uri($"https://api.github.com/repos/{_repository}/zipball/{_tag}"),
        [.. _assets]);

    /// <summary>
    /// The release as the REST API's JSON.
    /// </summary>
    public string ToJson() => JsonSerializer.Serialize(Build());
}
