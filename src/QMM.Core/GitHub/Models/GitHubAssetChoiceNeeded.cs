namespace QMM.Core.GitHub.Models;

/// <summary>
/// The release has several archives and no remembered pattern picks one: the user chooses.
/// </summary>
/// <param name="Candidates">The release's archives to choose from (at least two).</param>
public sealed record GitHubAssetChoiceNeeded(IReadOnlyList<GitHubReleaseAsset> Candidates) : GitHubAssetSelection;