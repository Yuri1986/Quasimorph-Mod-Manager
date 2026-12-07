namespace QMM.Core.Queue.Models;

/// <summary>
/// A GitHub repository from an Add by ID/URL line.
/// </summary>
/// <param name="Owner">The user or organization.</param>
/// <param name="Repository">The repository name, without a trailing <c>.git</c>.</param>
/// <param name="Tag">The release tag of a <c>.../releases/tag/&lt;tag&gt;</c> URL (a pinned install), or
/// <see langword="null" />.</param>
public sealed record GitHubRepositoryReference(string Owner, string Repository, string? Tag)
{
    /// <summary>
    /// The repository as <c>&lt;owner&gt;/&lt;repository&gt;</c>, as typed.
    /// </summary>
    public string FullName => $"{Owner}/{Repository}";
}