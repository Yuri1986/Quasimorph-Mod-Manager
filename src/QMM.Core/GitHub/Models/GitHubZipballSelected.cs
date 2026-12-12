namespace QMM.Core.GitHub.Models;

/// <summary>
/// The repository's source archive was remembered, and the release still has no archive: it is installed again
/// without asking.
/// </summary>
public sealed record GitHubZipballSelected : GitHubAssetSelection;