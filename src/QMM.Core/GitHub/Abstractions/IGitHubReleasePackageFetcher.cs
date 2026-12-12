using QMM.Core.GitHub.Models;
using QMM.Core.Import.Models;
using QMM.Core.Library.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// Fetches one file of a GitHub release as an extracted package: the file that the source's asset pattern picks
/// (asking only when it picks none), downloaded into a staging folder and extracted safely. Both staging folders are
/// deleted whatever happens.
/// </summary>
public interface IGitHubReleasePackageFetcher
{
    /// <summary>
    /// Chooses, downloads and extracts the file, then hands the package and the source to record (the chosen file's
    /// asset pattern, the release's tag and date) to <paramref name="installMods" /> and returns its outcome. A
    /// cancelled choice is <see cref="GitHubInstallOutcome.Cancelled" />; a staging folder that can't be created, a failed download or
    /// a failed extraction is logged and is <see cref="GitHubInstallOutcome.Failed" />, its error starting with "<paramref name="failureLabel" />: " when
    /// one is given (one of several files of an update).
    /// </summary>
    /// <param name="source">The source whose asset pattern picks the file, and whose
    /// <see cref="GitHubModSource.FullName" /> names the repository in prompts, progress and the log.</param>
    /// <param name="release">The release to fetch from.</param>
    /// <param name="failureLabel">What a failure is about, or <see langword="null" />.</param>
    /// <param name="installMods">Installs the mods of the package; the package is deleted once it returns.</param>
    /// <param name="progress">Receives the download and extraction steps.</param>
    /// <param name="cancellationToken">Cancels the download and the extraction.</param>
    Task<GitHubInstallOutcome> FetchAndInstallAsync(
        GitHubModSource source,
        GitHubRelease release,
        string? failureLabel,
        Func<GitHubModSource, ImportPackage, Task<GitHubInstallOutcome>> installMods,
        IProgress<string>? progress,
        CancellationToken cancellationToken);
}