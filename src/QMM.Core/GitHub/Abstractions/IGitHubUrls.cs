using System.Diagnostics.CodeAnalysis;

using QMM.Core.Queue.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// What QMM knows about GitHub addresses that a user types: the host, and the repository, releases and release pages.
/// </summary>
public interface IGitHubUrls
{
    /// <summary>
    /// Whether <paramref name="uri" /> is an absolute address on <c>github.com</c> or <c>www.github.com</c> (any
    /// case). The scheme isn't checked.
    /// </summary>
    bool IsGitHubHost(Uri uri);

    /// <summary>
    /// The repository that the path of <paramref name="uri" /> names: <c>/&lt;owner&gt;/&lt;repo&gt;</c> (a trailing
    /// <c>.git</c> is dropped), optionally followed by <c>/releases</c> or <c>/releases/tag/&lt;tag&gt;</c> (a tag may
    /// contain slashes). Segments are unescaped; the owner follows GitHub's user name rule (a letter or digit, then up
    /// to 38 letters, digits or hyphens) and the repository name is 1 to 100 letters, digits, <c>.</c>, <c>_</c> or
    /// <c>-</c>, but not <c>.</c> or <c>..</c>. The host isn't checked.
    /// </summary>
    bool TryGetRepository(Uri uri, [NotNullWhen(true)] out GitHubRepositoryReference? repository);
}