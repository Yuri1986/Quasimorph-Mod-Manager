using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Abstractions;

/// <summary>
/// The update rules of the spec's "Mod updates" section, in one place for the update check and the library status.
/// </summary>
public interface IModVersionComparer
{
    /// <summary>
    /// Whether <paramref name="remote" /> is an update QMM offers for <paramref name="mod" />: it is newer
    /// (<see cref="IsNewer" />) and the mod isn't pinned. A pinned Workshop or GitHub mod never is.
    /// </summary>
    bool IsOutdated(InstalledMod mod, RemoteModVersion remote);

    /// <summary>
    /// Whether <paramref name="remote" /> is newer than what is installed in <paramref name="mod" />, pin or not. A
    /// Workshop mod has a newer version when the remote <c>time_updated</c> is newer than the recorded baseline; one
    /// with an unknown baseline never has. A GitHub mod has one when the release's tag differs from the installed one
    /// and it was published later (or the installed release's date is unknown). Archive and manual mods never have.
    /// The library uses it to name a pinned Workshop mod's newer version in the details panel.
    /// </summary>
    bool IsNewer(InstalledMod mod, RemoteModVersion remote);

    /// <summary>
    /// Whether a GitHub release tagged <paramref name="tag" /> and published at <paramref name="publishedAt" /> is an
    /// update for the release recorded in <paramref name="installed" />: its tag differs and it was published later, or
    /// the installed release's date is unknown. Pinning isn't looked at; <see cref="IsOutdated" /> skips pinned mods
    /// first. The queue's "Update available" badge uses this rule too.
    /// </summary>
    bool IsNewerRelease(GitHubModSource installed, string tag, DateTimeOffset publishedAt);
}