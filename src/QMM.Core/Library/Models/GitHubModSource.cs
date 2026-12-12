using System.Globalization;
using System.Text.Json.Serialization;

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
    /// <see cref="Key" /> in one case, so that keys of the same repository are equal: GitHub ignores case in owner and
    /// repository names. The download queue identifies a GitHub item by it.
    /// </summary>
    [JsonIgnore]
    public string RepositoryKey => Key.ToUpperInvariant();

    /// <summary>
    /// Mods whose keys are equal (compared without case) get the same release from an update check or an update:
    /// the same repository and the same choice about pre-releases.
    /// </summary>
    [JsonIgnore]
    public string ReleaseKey => string.Create(CultureInfo.InvariantCulture, $"{Owner}/{Repo}/{IncludePrerelease}");

    /// <summary>
    /// Whether <paramref name="other" /> names the same repository: equal <see cref="RepositoryKey" />s.
    /// </summary>
    public bool IsSameRepository(GitHubModSource other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return string.Equals(RepositoryKey, other.RepositoryKey, StringComparison.Ordinal);
    }
}