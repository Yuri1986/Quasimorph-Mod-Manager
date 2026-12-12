using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubTargetChooser" /> on <see cref="IGitHubAssetSelector" /> and <see cref="IGitHubChoices" />.
/// </summary>
public sealed class GitHubTargetChooser : IGitHubTargetChooser
{
    /// <summary>
    /// The name shown for the repository's source archive.
    /// </summary>
    public const string ZipballDisplayName = "Source code";

    private readonly IGitHubAssetSelector _selector;
    private readonly IGitHubChoices _choices;

    public GitHubTargetChooser(IGitHubAssetSelector selector, IGitHubChoices choices)
    {
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(choices);
        _selector = selector;
        _choices = choices;
    }

    /// <inheritdoc />
    public async Task<GitHubTargetChoice> ChooseAsync(string name, string repository, GitHubRelease release, GitHubAssetChoice? remembered)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(release);
        return _selector.Select(release, remembered) switch
        {
            GitHubAssetSelected selected => Asset(selected.Asset),
            GitHubZipballSelected when release.ZipballUrl is not null => Zipball(repository, release),
            GitHubAssetChoiceNeeded choice => await ChooseAssetAsync(name, release, choice.Candidates).ConfigureAwait(false),
            // No archive, or a remembered source archive the release no longer offers: the source archive is offered.
            _ => await OfferZipballAsync(name, repository, release).ConfigureAwait(false),
        };
    }

    private async Task<GitHubTargetChoice> ChooseAssetAsync(string name, GitHubRelease release, IReadOnlyList<GitHubReleaseAsset> candidates)
    {
        var chosen = await _choices.ChooseAssetAsync(name, release, candidates).ConfigureAwait(false);
        return chosen is null ? new GitHubTargetChoice(GitHubTargetChoiceStatus.NoAssetChosen, null, null) : Asset(chosen);
    }

    private async Task<GitHubTargetChoice> OfferZipballAsync(string name, string repository, GitHubRelease release) =>
        release.ZipballUrl is not null && await _choices.ConfirmZipballAsync(name, release).ConfigureAwait(false)
            ? Zipball(repository, release)
            : new GitHubTargetChoice(GitHubTargetChoiceStatus.NoArchive, null, null);

    private GitHubTargetChoice Asset(GitHubReleaseAsset asset) =>
        new(GitHubTargetChoiceStatus.Chosen, _selector.ForAsset(asset), asset.Name);

    private GitHubTargetChoice Zipball(string repository, GitHubRelease release) =>
        new(GitHubTargetChoiceStatus.Chosen, _selector.ForZipball(repository, release), ZipballDisplayName);
}