namespace QMM.Core.GitHub.Models;

/// <summary>
/// How choosing the file of a release ended.
/// </summary>
public enum GitHubTargetChoiceStatus
{
    /// <summary>
    /// A file was chosen.
    /// </summary>
    Chosen,

    /// <summary>
    /// The release has several archives and the user cancelled the choice among them.
    /// </summary>
    NoAssetChosen,

    /// <summary>
    /// The release has no archive, and it has no source archive or the user declined it.
    /// </summary>
    NoArchive,
}