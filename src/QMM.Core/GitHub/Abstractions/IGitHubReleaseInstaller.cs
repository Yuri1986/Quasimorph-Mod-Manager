using QMM.Core.GitHub.Models;
using QMM.Core.Library.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// Installs a repository's release (spec "From GitHub", Running): the release (a pinned source's own tag), the asset
/// by the remembered pattern (asking only when it doesn't pick one), the download into staging, the archive steps, the
/// mod picker for a mod pack (first installs only), then the install path. Used by the download queue and by mod
/// updates. The caller has already passed the operation guard.
/// </summary>
public interface IGitHubReleaseInstaller
{
    /// <summary>
    /// Downloads and installs the release <paramref name="source" /> points to. The state records the source with the
    /// installed release's tag, <c>published_at</c> and the asset pattern used.
    /// </summary>
    /// <param name="source">The repository, its remembered asset pattern and whether it is pinned.</param>
    /// <param name="progress">Receives a short description of the current step.</param>
    /// <param name="cancellationToken">Stops the download or install in progress.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<GitHubInstallOutcome> InstallAsync(
        GitHubModSource source,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the installed mods of one update group (the same repository and pre-release option,
    /// <see cref="GitHubModSource.ReleaseKey" />) to the release their source finds, without the mod picker. From a
    /// mod pack only the package's mods that match a mod of <paramref name="mods" /> by <c>UniqueModName</c> are
    /// installed; a mod of the group that the release no longer contains fails with
    /// "&lt;title&gt;: the release no longer contains this mod." (one with an unreadable manifest with
    /// "&lt;title&gt;: its modmanifest.json can't be read, so it can't be matched to the release."), and the others
    /// still install. Each asset pattern of the mods is downloaded once and matched only against its own mods. Each
    /// mod keeps its own recorded source with the installed release's tag and <c>published_at</c> (and the new
    /// pattern when its file had to be chosen again). Only a group of one mod whose release holds one mod installs
    /// it into that mod's own folder whatever its <c>UniqueModName</c>.
    /// </summary>
    /// <param name="mods">The group's installed mods, at least one, each with a <see cref="GitHubModSource" /> of the
    /// same <see cref="GitHubModSource.ReleaseKey" />, none pinned. The first one's source reads the release.</param>
    /// <param name="progress">Receives a short description of the current step.</param>
    /// <param name="cancellationToken">Stops the download or install in progress.</param>
    /// <exception cref="ArgumentException"><paramref name="mods" /> is empty, holds a mod without a GitHub source, mods
    /// of different release keys, or a pinned mod.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<GitHubInstallOutcome> UpdateAsync(
        IReadOnlyList<InstalledMod> mods,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default);
}