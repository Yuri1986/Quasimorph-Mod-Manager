using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubUrls" /> by pattern only; nothing is looked up.
/// </summary>
public sealed partial class GitHubUrls : IGitHubUrls
{
    private const string GitHubHost = "github.com";

    /// <inheritdoc />
    public bool IsGitHubHost(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (!uri.IsAbsoluteUri)
        {
            return false;
        }

        var host = uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host;
        return string.Equals(host, GitHubHost, StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public bool TryGetRepository(Uri uri, [NotNullWhen(true)] out GitHubRepositoryReference? repository)
    {
        ArgumentNullException.ThrowIfNull(uri);
        repository = null;
        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(Uri.UnescapeDataString)
            .ToArray();
        if (segments.Length < 2)
        {
            return false;
        }

        var owner = segments[0];
        var name = segments[1].EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? segments[1][..^4] : segments[1];
        if (!IsOwnerAndName(owner, name))
        {
            return false;
        }

        var rest = segments[2..];
        string? tag = null;
        var isRepositoryOrReleases = rest.Length == 0 || (rest.Length == 1 && IsReleases(rest[0]));
        if (!isRepositoryOrReleases)
        {
            if (rest.Length < 3 || !IsReleases(rest[0]) || !string.Equals(rest[1], "tag", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            // A tag may itself contain slashes (for example "release/1.2").
            tag = string.Join('/', rest[2..]);
        }

        repository = new GitHubRepositoryReference(owner, name, tag);
        return true;
    }

    /// <inheritdoc />
    public bool TryParseFullName(string fullName, [NotNullWhen(true)] out GitHubRepositoryReference? repository)
    {
        ArgumentNullException.ThrowIfNull(fullName);
        repository = null;
        var parts = fullName.Split('/');
        if (parts.Length != 2 || !IsOwnerAndName(parts[0], parts[1]))
        {
            return false;
        }

        repository = new GitHubRepositoryReference(parts[0], parts[1], null);
        return true;
    }

    /// <inheritdoc />
    public Uri OwnerPage(string owner)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        return new Uri($"https://{GitHubHost}/{Uri.EscapeDataString(owner)}");
    }

    /// <inheritdoc />
    public Uri RepositoryPage(string owner, string repo)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return new Uri($"{OwnerPage(owner).AbsoluteUri}/{Uri.EscapeDataString(repo)}");
    }

    /// <inheritdoc />
    public Uri ReleasesPage(string owner, string repo) => new(RepositoryPage(owner, repo).AbsoluteUri + "/releases");

    /// <inheritdoc />
    public Uri ReleasePage(string owner, string repo, string tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        return new Uri($"{ReleasesPage(owner, repo).AbsoluteUri}/tag/{string.Join('/', tag.Split('/').Select(Uri.EscapeDataString))}");
    }

    private static bool IsOwnerAndName(string owner, string name) =>
        Owner().IsMatch(owner) && Repository().IsMatch(name) && name is not ("." or "..");

    private static bool IsReleases(string segment) => string.Equals(segment, "releases", StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex("^[A-Za-z0-9](?:[A-Za-z0-9-]{0,38})\\z", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Owner();

    [GeneratedRegex("^[A-Za-z0-9._-]{1,100}\\z", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Repository();
}