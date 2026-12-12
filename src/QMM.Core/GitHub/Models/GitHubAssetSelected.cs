namespace QMM.Core.GitHub.Models;

/// <summary>
/// One archive of the release is clear: the only one, or the one the remembered pattern matches.
/// </summary>
/// <param name="Asset">The archive to install.</param>
public sealed record GitHubAssetSelected(GitHubReleaseAsset Asset) : GitHubAssetSelection;