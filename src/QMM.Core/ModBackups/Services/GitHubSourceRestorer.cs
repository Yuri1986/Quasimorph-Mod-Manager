using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Import.Models;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModBackups.Abstractions;
using QMM.Core.ModBackups.Models;

namespace QMM.Core.ModBackups.Services;

/// <summary>
/// <see cref="IModSourceRestorer" /> for GitHub mods: a <see cref="GitHubReleaseModSource" /> that reinstalls into the
/// recorded folder while state still tracks it there, once the recorded repository is a valid one.
/// </summary>
public sealed class GitHubSourceRestorer : IModSourceRestorer
{
    private readonly IGitHubUrls _gitHubUrls;
    private readonly IModPageLinks _pageLinks;
    private readonly StringComparison _folderComparison;
    private readonly ILogger<GitHubSourceRestorer> _logger;

    public GitHubSourceRestorer(
        IGitHubUrls gitHubUrls,
        IModPageLinks pageLinks,
        IAppDataLocation location,
        ILogger<GitHubSourceRestorer> logger)
    {
        ArgumentNullException.ThrowIfNull(gitHubUrls);
        ArgumentNullException.ThrowIfNull(pageLinks);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(logger);
        _gitHubUrls = gitHubUrls;
        _pageLinks = pageLinks;
        _folderComparison = location.PathComparison;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool Handles(ModBackupEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Source is GitHubModSource;
    }

    /// <inheritdoc />
    public IModSource? Restore(FoundModRoot root, ModBackupEntry entry)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(entry);

        var gitHub = (GitHubModSource)entry.Source;
        if (!IsRepository(gitHub))
        {
            _logger.LogWarning("The backup of {ModFolder} names an invalid GitHub repository; it is imported as an archive", entry.Folder);
            return null;
        }

        return new GitHubReleaseModSource(
            root.Path,
            gitHub,
            GitHubReleaseShape.ModPack,
            _folderComparison,
            TrackedFolder: entry.Folder);
    }

    private bool IsRepository(GitHubModSource source) =>
        !string.IsNullOrWhiteSpace(source.Owner)
        && !string.IsNullOrWhiteSpace(source.Repo)
        && !string.IsNullOrWhiteSpace(source.AssetPattern)
        && source.Tag is not null
        && TryGetRepositoryPage(source) is { } uri
        && _gitHubUrls.TryGetRepository(uri, out var repository)
        && repository.Tag is null
        && string.Equals(repository.Owner, source.Owner, StringComparison.Ordinal)
        && string.Equals(repository.Repository, source.Repo, StringComparison.Ordinal);

    // Names from a damaged file may not even make an address (too long for a URI): then they name no repository.
    private Uri? TryGetRepositoryPage(GitHubModSource source)
    {
        try
        {
            return _pageLinks.GitHubRepositoryPage(source.Owner, source.Repo);
        }
        catch (UriFormatException)
        {
            return null;
        }
    }
}