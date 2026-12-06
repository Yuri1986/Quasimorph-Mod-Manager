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
    public async Task<GitHubTargetChoice> ChooseAsync(string name, string repository, GitHubRelease release, string? assetPattern)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(release);
        var selection = _selector.Select(release, assetPattern);
        if (selection.Asset is { } asset)
        {
            return Asset(asset);
        }

        if (selection.UseZipball && release.ZipballUrl is not null)
        {
            return Zipball(repository, release);
        }

        if (selection.Candidates.Count > 1)
        {
            var chosen = await _choices.ChooseAssetAsync(name, release, selection.Candidates).ConfigureAwait(false);
            return chosen is null ? new GitHubTargetChoice(GitHubTargetChoiceStatus.NoAssetChosen, null, null) : Asset(chosen);
        }

        return release.ZipballUrl is not null && await _choices.ConfirmZipballAsync(name, release).ConfigureAwait(false)
            ? Zipball(repository, release)
            : new GitHubTargetChoice(GitHubTargetChoiceStatus.NoArchive, null, null);
    }

    private GitHubTargetChoice Asset(GitHubReleaseAsset asset) =>
        new(GitHubTargetChoiceStatus.Chosen, _selector.ForAsset(asset), asset.Name);

    private GitHubTargetChoice Zipball(string repository, GitHubRelease release) =>
        new(GitHubTargetChoiceStatus.Chosen, _selector.ForZipball(repository, release), ZipballDisplayName);
}