using System.Text.Json.Serialization;

using QMM.Core.GitHub.Models;
using QMM.Core.ModLists.Models;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.Library.Models;

/// <summary>
/// A GitHub release asset; updatable through GitHub Releases.
/// </summary>
/// <param name="Owner">The repository owner.</param>
/// <param name="Repo">The repository name.</param>
/// <param name="AssetPattern">The pattern that picks the release asset.</param>
/// <param name="Tag">The installed release's tag.</param>
/// <param name="PublishedAt">When the installed release was published (UTC).</param>
/// <param name="IncludePrerelease">Whether updates consider prereleases.</param>
/// <param name="Pinned">Whether the mod was installed from one release's URL (<c>.../releases/tag/&lt;tag&gt;</c>), so
/// no updates are offered.</param>
public sealed record GitHubModSource(
    string Owner,
    string Repo,
    string AssetPattern,
    string Tag,
    DateTimeOffset? PublishedAt,
    bool IncludePrerelease,
    bool Pinned = false) : ModSource
{
    /// <inheritdoc />
    public override bool IsUpdatable => true;

    /// <inheritdoc />
    [JsonIgnore]
    public override bool IsPinned => Pinned;

    /// <summary>
    /// The repository as <c>&lt;owner&gt;/&lt;repo&gt;</c>, as recorded: for prompts, progress, labels and the log.
    /// </summary>
    [JsonIgnore]
    public string FullName => $"{Owner}/{Repo}";

    /// <summary>
    /// Identifies the repository in update progress: <c>github:&lt;owner&gt;/&lt;repo&gt;</c>, as recorded (the
    /// download queue uses <see cref="RepositoryKey" />).
    /// </summary>
    [JsonIgnore]
    public string Key => $"github:{FullName}";

    /// <summary>
    /// <see cref="Key" /> in one case, so that keys of the same repository (by <see cref="KeyComparer" />) are equal as
    /// strings. The download queue identifies a GitHub item by it.
    /// </summary>
    [JsonIgnore]
    public string RepositoryKey => Key.ToUpperInvariant();

    /// <summary>
    /// Compares <see cref="Key" />s and <see cref="ReleaseKey" />s: without case, because GitHub ignores case in owner
    /// and repository names.
    /// </summary>
    public static readonly StringComparer KeyComparer = StringComparer.OrdinalIgnoreCase;

    /// <summary>
    /// The releases updates consider: <see cref="GitHubReleaseChannel.IncludingPrereleases" /> when
    /// <see cref="IncludePrerelease" /> is set.
    /// </summary>
    [JsonIgnore]
    public GitHubReleaseChannel ReleaseChannel =>
        IncludePrerelease ? GitHubReleaseChannel.IncludingPrereleases : GitHubReleaseChannel.Stable;

    /// <summary>
    /// Mods whose keys are equal (by <see cref="KeyComparer" />) get the same release from an update check or an
    /// update: the same repository and the same choice about pre-releases. It is <see cref="Key" />, with
    /// <c>/prerelease</c> appended when the mod takes pre-releases, and names the repository's tile in update progress.
    /// </summary>
    [JsonIgnore]
    public string ReleaseKey => IncludePrerelease ? $"{Key}/prerelease" : Key;

    /// <summary>
    /// Whether <paramref name="other" /> names the same repository: equal <see cref="Key" />s by
    /// <see cref="KeyComparer" />.
    /// </summary>
    public bool IsSameRepository(GitHubModSource other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return KeyComparer.Equals(Key, other.Key);
    }

    /// <inheritdoc />
    public override ModSource AsPinned() => this with { Pinned = true };

    /// <inheritdoc />
    public override ModSource AsUnpinned() => this with { Pinned = false };

    /// <summary>
    /// The remote version is newer when it is a release (<see cref="IsUpdatedByRelease" />).
    /// </summary>
    public override bool IsUpdatedBy(RemoteModVersion remote, ModStateEntry? state)
    {
        ArgumentNullException.ThrowIfNull(remote);
        return remote is { Tag: { } tag, UpdatedAt: { } publishedAt } && IsUpdatedByRelease(tag, publishedAt);
    }

    /// <summary>
    /// Whether a release tagged <paramref name="tag" /> and published at <paramref name="publishedAt" /> is an update
    /// for the release recorded here: its tag differs and it was published later, or the installed release's date is
    /// unknown. Pinning isn't looked at.
    /// </summary>
    public bool IsUpdatedByRelease(string tag, DateTimeOffset publishedAt)
    {
        ArgumentNullException.ThrowIfNull(tag);
        return !string.Equals(tag, Tag, StringComparison.Ordinal)
            && (PublishedAt is not { } installedAt || publishedAt > installedAt);
    }

    /// <inheritdoc />
    public override ModListEntry ToListEntry(string uniqueModName, string? title) =>
        new(uniqueModName, title, GitHubRepository: FullName);
}