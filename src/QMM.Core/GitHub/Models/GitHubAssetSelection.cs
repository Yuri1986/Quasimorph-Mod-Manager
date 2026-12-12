namespace QMM.Core.GitHub.Models;

/// <summary>
/// Which file of a release to install, as far as it can be decided without asking: one of
/// <see cref="GitHubAssetSelected" />, <see cref="GitHubZipballSelected" />, <see cref="GitHubAssetChoiceNeeded" /> and
/// <see cref="GitHubNoArchiveFound" />.
/// </summary>
public abstract record GitHubAssetSelection
{
    private protected GitHubAssetSelection()
    {
    }
}