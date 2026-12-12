namespace QMM.Core.GitHub.Models;

/// <summary>
/// The release has no archive QMM can install (and the source archive wasn't remembered): the user is offered the
/// repository's source archive.
/// </summary>
public sealed record GitHubNoArchiveFound : GitHubAssetSelection;