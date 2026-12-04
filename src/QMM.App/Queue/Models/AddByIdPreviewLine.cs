using QMM.Core.Queue.Models;

namespace QMM.App.Queue.Models;

/// <summary>
/// One line of the Add by link or ID preview: what the line was read as.
/// </summary>
/// <param name="Label">The item: "Workshop 123", "owner/repo", or the text that wasn't recognised.</param>
/// <param name="Note">What it is, or why it is skipped.</param>
/// <param name="Kind">The kind the line was classified as.</param>
public sealed record AddByIdPreviewLine(string Label, string Note, ModInputKind Kind)
{
    /// <summary>
    /// Whether the line is a Workshop item or collection.
    /// </summary>
    public bool IsWorkshop => Kind == ModInputKind.Workshop;

    /// <summary>
    /// Whether the line is a GitHub repository.
    /// </summary>
    public bool IsGitHub => Kind == ModInputKind.GitHub;

    /// <summary>
    /// Whether the line is skipped.
    /// </summary>
    public bool IsRejected => Kind == ModInputKind.Rejected;
}