using System.Diagnostics.CodeAnalysis;

using QMM.Core.Queue.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// What QMM knows about GitHub addresses: reading the host and the repository, releases and release pages from an
/// address a user types, and building those pages.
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

    /// <summary>
    /// The repository that <paramref name="fullName" /> names as exactly <c>&lt;owner&gt;/&lt;repo&gt;</c>, with the
    /// owner and repository name rules of <see cref="TryGetRepository" />. Nothing is unescaped, trimmed or dropped
    /// (not even a trailing <c>.git</c>), and there is no tag.
    /// </summary>
    bool TryParseFullName(string fullName, [NotNullWhen(true)] out GitHubRepositoryReference? repository);

    /// <summary>
    /// The GitHub user's or organization's page: <c>https://github.com/&lt;owner&gt;</c>, the owner escaped.
    /// </summary>
    Uri OwnerPage(string owner);

    /// <summary>
    /// The repository's page: <c>https://github.com/&lt;owner&gt;/&lt;repo&gt;</c>, each name escaped.
    /// </summary>
    Uri RepositoryPage(string owner, string repo);

    /// <summary>
    /// The repository's releases page: <c>https://github.com/&lt;owner&gt;/&lt;repo&gt;/releases</c>.
    /// </summary>
    Uri ReleasesPage(string owner, string repo);

    /// <summary>
    /// One release's page: <c>https://github.com/&lt;owner&gt;/&lt;repo&gt;/releases/tag/&lt;tag&gt;</c>, each part of
    /// the tag between slashes escaped.
    /// </summary>
    Uri ReleasePage(string owner, string repo, string tag);
}