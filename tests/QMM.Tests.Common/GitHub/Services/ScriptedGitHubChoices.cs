using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Import.Models;

namespace QMM.Tests.Common.GitHub.Services;

/// <summary>
/// <see cref="IGitHubChoices" /> with scripted answers, recording every question.
/// </summary>
public sealed class ScriptedGitHubChoices : IGitHubChoices
{
    /// <summary>
    /// Picks the asset from the candidates; by default none (cancelled).
    /// </summary>
    public Func<IReadOnlyList<GitHubReleaseAsset>, GitHubReleaseAsset?> ChooseAsset { get; set; } = _ => null;

    /// <summary>
    /// The answer to the source-archive question.
    /// </summary>
    public bool AcceptZipball { get; set; }

    /// <summary>
    /// Picks the mods of a package; by default all of them.
    /// </summary>
    public Func<ImportPackage, IReadOnlyList<FoundModRoot>> SelectMods { get; set; } = package => package.Roots;

    /// <summary>
    /// The candidates of every asset question, in order.
    /// </summary>
    public List<IReadOnlyList<GitHubReleaseAsset>> AssetQuestions { get; } = [];

    /// <summary>
    /// The repositories of every source-archive question, in order.
    /// </summary>
    public List<string> ZipballQuestions { get; } = [];

    /// <summary>
    /// The package of every mod-picker question, in order.
    /// </summary>
    public List<ImportPackage> ModQuestions { get; } = [];

    /// <inheritdoc />
    public Task<GitHubReleaseAsset?> ChooseAssetAsync(string repository, GitHubRelease release, IReadOnlyList<GitHubReleaseAsset> candidates)
    {
        AssetQuestions.Add(candidates);
        return Task.FromResult(ChooseAsset(candidates));
    }

    /// <inheritdoc />
    public Task<bool> ConfirmZipballAsync(string repository, GitHubRelease release)
    {
        ZipballQuestions.Add(repository);
        return Task.FromResult(AcceptZipball);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<FoundModRoot>> SelectModsAsync(ImportPackage package)
    {
        ModQuestions.Add(package);
        return Task.FromResult(SelectMods(package));
    }
}