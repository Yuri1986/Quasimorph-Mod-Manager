using QMM.Core.GitHub.Models;
using QMM.Core.Import.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// The questions a GitHub install may have to ask the user. QMM.App answers them with dialogs; tests script them.
/// </summary>
public interface IGitHubChoices
{
    /// <summary>
    /// Asks which of several archives of <paramref name="release" /> to install. The choice is remembered as a pattern
    /// by the caller.
    /// </summary>
    /// <param name="repository">The repository as <c>owner/repo</c>, for the question.</param>
    /// <param name="release">The release.</param>
    /// <param name="candidates">The archives, at least two.</param>
    /// <returns>The chosen archive, or <see langword="null" /> when the user cancelled.</returns>
    Task<GitHubReleaseAsset?> ChooseAssetAsync(string repository, GitHubRelease release, IReadOnlyList<GitHubReleaseAsset> candidates);

    /// <summary>
    /// Offers the repository's source archive for a release without archives, with the warning that it usually holds
    /// source code that needs building.
    /// </summary>
    /// <returns>Whether the user wants to try it.</returns>
    Task<bool> ConfirmZipballAsync(string repository, GitHubRelease release);

    /// <summary>
    /// Returns the only mod of <paramref name="package" />, or asks which of several to install.
    /// </summary>
    /// <returns>The mods to install; empty when the user cancelled.</returns>
    Task<IReadOnlyList<FoundModRoot>> SelectModsAsync(ImportPackage package);
}
