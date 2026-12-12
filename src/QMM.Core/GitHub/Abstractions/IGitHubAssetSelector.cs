using QMM.Core.GitHub.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// Picks the release file to install (spec "From GitHub", Pick the asset) and derives the
/// <see cref="GitHubAssetChoice" /> that remembers it. Pure: nothing is asked or downloaded.
/// </summary>
public interface IGitHubAssetSelector
{
    /// <summary>
    /// Chooses among <paramref name="release" />'s archives (files QMM can install: <c>.zip</c>, <c>.tar.gz</c>,
    /// <c>.tgz</c>). With a <paramref name="remembered" /> pattern: the one archive it matches (<c>*</c> stands for one
    /// or more characters; letters match ignoring case); with the remembered source archive: that, while there is still
    /// no archive. Otherwise (no pattern, or it matches zero or several): the only archive, or the archives to
    /// choose from.
    /// </summary>
    GitHubAssetSelection Select(GitHubRelease release, GitHubAssetChoice? remembered);

    /// <summary>
    /// The download for <paramref name="asset" />, with its <see cref="GitHubAssetChoice.Pattern" />: the asset name with
    /// its version numbers turned into a wildcard (<c>MyMod-1.4.2.zip</c> → <c>MyMod-*.zip</c>).
    /// </summary>
    GitHubDownloadTarget ForAsset(GitHubReleaseAsset asset);

    /// <summary>
    /// The download for the repository's source archive of <paramref name="release" />.
    /// </summary>
    /// <param name="repository">The repository name, used in the file name.</param>
    /// <param name="release">The release.</param>
    /// <exception cref="InvalidOperationException">The release has no source archive address.</exception>
    GitHubDownloadTarget ForZipball(string repository, GitHubRelease release);
}