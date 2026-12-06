using System.Diagnostics.CodeAnalysis;

namespace QMM.Core.GitHub.Models;

/// <summary>
/// The file of a release chosen to install, or why none was.
/// </summary>
/// <param name="Status">How the choice ended.</param>
/// <param name="Target">The download, when <see cref="IsChosen" />.</param>
/// <param name="DisplayName">The file's name as shown to the user (the asset's name, or "Source code"), when
/// <see cref="IsChosen" />.</param>
public sealed record GitHubTargetChoice(GitHubTargetChoiceStatus Status, GitHubDownloadTarget? Target, string? DisplayName)
{
    /// <summary>
    /// Whether a file was chosen.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Target), nameof(DisplayName))]
    public bool IsChosen => Status == GitHubTargetChoiceStatus.Chosen;
}