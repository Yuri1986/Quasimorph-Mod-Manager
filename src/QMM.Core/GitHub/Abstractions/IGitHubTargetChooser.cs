using QMM.Core.GitHub.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// Chooses the file of a release to install (spec "From GitHub", Pick the asset): the one archive that is clear, else
/// the source archive a remembered pattern asks for, else the user's choice among several archives, else the source
/// archive when the user confirms it.
/// </summary>
public interface IGitHubTargetChooser
{
    /// <summary>
    /// Chooses the file of <paramref name="release" />, asking through <see cref="IGitHubChoices" /> only when
    /// <paramref name="remembered" /> doesn't decide it.
    /// </summary>
    /// <param name="name">The repository as <c>owner/repo</c>, for the questions.</param>
    /// <param name="repository">The repository's name, for the source archive's file name.</param>
    /// <param name="release">The release.</param>
    /// <param name="remembered">The remembered choice, or <see langword="null" /> for a repository added just now.</param>
    Task<GitHubTargetChoice> ChooseAsync(string name, string repository, GitHubRelease release, GitHubAssetChoice? remembered);
}