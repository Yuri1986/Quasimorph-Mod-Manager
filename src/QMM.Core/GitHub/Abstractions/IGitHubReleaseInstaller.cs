using QMM.Core.GitHub.Models;
using QMM.Core.Library.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// Installs a repository's release (spec "From GitHub", Running): the release (a pinned source's own tag), the asset
/// by the remembered pattern (asking only when it doesn't pick one), the download into staging, the archive steps, the
/// mod picker for a mod pack, then the install path. Used by the download queue and by mod updates. The caller has
/// already passed the operation guard.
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
}