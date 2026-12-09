using Microsoft.Extensions.Logging;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.SelfUpdate.Abstractions;
using QMM.Core.SelfUpdate.Models;
using QMM.Core.Settings.Models;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Versioning.Abstractions;

namespace QMM.Core.SelfUpdate.Services;

/// <summary>
/// <see cref="ISelfUpdateService" /> for copies Velopack didn't install (the plain archives): it reads the newest
/// release of <see cref="ProductInfo.UpdateRepository" /> that the update channel offers, through
/// <see cref="IGitHubReleaseClient" /> (drafts never; the Stable channel asks for GitHub's latest release, the others
/// take the highest version among the releases the channel offers), compares its tag with the running version, and
/// "Update now" opens the release page. No release on the channel yet is its own answer, not a failure. It never touches a file. Without
/// a stored GitHub token the request is anonymous.
/// </summary>
public sealed class NotifyOnlySelfUpdateService : ISelfUpdateService
{
    // GitHub's maximum page: release candidates and developer builds pile up until the next stable release (ADR 0013).
    private const int ReleasesPageSize = 100;

    private readonly IGitHubReleaseClient _releases;
    private readonly IVersionProvider _version;
    private readonly ISemanticVersionComparer _comparer;
    private readonly IUpdateChannelPolicy _channels;
    private readonly IShellLauncher _shell;
    private readonly ILogger<NotifyOnlySelfUpdateService> _logger;

    public NotifyOnlySelfUpdateService(
        IGitHubReleaseClient releases,
        IVersionProvider version,
        ISemanticVersionComparer comparer,
        IUpdateChannelPolicy channels,
        IShellLauncher shell,
        ILogger<NotifyOnlySelfUpdateService> logger)
    {
        ArgumentNullException.ThrowIfNull(releases);
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(comparer);
        ArgumentNullException.ThrowIfNull(channels);
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(logger);
        _releases = releases;
        _version = version;
        _comparer = comparer;
        _channels = channels;
        _shell = shell;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<SelfUpdateCheckResult> CheckAsync(QmmUpdateChannel channel, CancellationToken cancellationToken = default)
    {
        var current = _version.InformationalVersion;
        var lookup = await FindNewestAsync(channel, cancellationToken).ConfigureAwait(false);
        if (lookup.Error is { Kind: GitHubApiErrorKind.NotFound })
        {
            // Nothing published on the channel yet (on Stable, for example, while only pre-releases exist).
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("No QMM release is published on the {Channel} channel yet (running {Version})", channel, current);
            }

            return SelfUpdateCheckResult.NoReleaseOnChannel(current);
        }

        if (!lookup.IsSuccess)
        {
            _logger.LogWarning("Couldn't check for QMM updates: {Error}", lookup.Error.Message);
            return SelfUpdateCheckResult.Failed(current, lookup.Error.Message);
        }

        var release = lookup.Release;
        if (!_comparer.TryCompare(release.TagName, current, out var compared))
        {
            _logger.LogWarning(
                "Couldn't compare QMM's newest release {Tag} with the running version {Version}",
                release.TagName,
                current);
            return SelfUpdateCheckResult.Failed(
                current,
                $"QMM's newest release is tagged \"{release.TagName}\", which isn't a version QMM can compare with {current}.");
        }

        if (compared <= 0)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("QMM {Version} is up to date (newest release {Tag})", current, release.TagName);
            }

            return SelfUpdateCheckResult.UpToDate(current);
        }

        var newVersion = release.TagName.TrimStart('v', 'V');
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("QMM {NewVersion} is available (running {Version}, manual copy)", newVersion, current);
        }

        var page = release.HtmlUrl ?? new Uri($"https://github.com/{ProductInfo.UpdateRepository}/releases/tag/{Uri.EscapeDataString(release.TagName)}");
        return SelfUpdateCheckResult.Available(new SelfUpdateOffer(
            current,
            newVersion,
            string.IsNullOrWhiteSpace(release.Body) ? null : release.Body,
            page,
            UpdatesInPlace: false));
    }

    /// <inheritdoc />
    public async Task<SelfUpdateOutcome> UpdateAsync(
        SelfUpdateOffer offer,
        QmmUpdateChannel channel,
        IProgress<int>? progress,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offer);
        await _shell.OpenUrlAsync(offer.ReleasePage, cancellationToken).ConfigureAwait(false);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Opened the release page of QMM {NewVersion}: {Page}", offer.NewVersion, offer.ReleasePage);
        }

        return SelfUpdateOutcome.ReleasePageOpened;
    }

    // The newest release the channel offers. Stable asks GitHub's /releases/latest (the newest stable release); the
    // other channels list the releases and take the highest offered version, so a release candidate published after
    // a developer build doesn't hide it from a developer copy, and the other way round.
    private async Task<GitHubReleaseLookup> FindNewestAsync(QmmUpdateChannel channel, CancellationToken cancellationToken)
    {
        var (owner, repository) = SplitRepository();
        if (channel == QmmUpdateChannel.Stable)
        {
            return await _releases.GetReleaseAsync(owner, repository, tag: null, includePrerelease: false, cancellationToken).ConfigureAwait(false);
        }

        var list = await _releases.ListReleasesAsync(owner, repository, ReleasesPageSize, cancellationToken).ConfigureAwait(false);
        if (!list.IsSuccess)
        {
            return GitHubReleaseLookup.Failed(list.Error);
        }

        GitHubRelease? newest = null;
        foreach (var release in list.Releases.Where(release => _channels.Offers(channel, release.TagName)))
        {
            if (newest is null || (_comparer.TryCompare(release.TagName, newest.TagName, out var compared) && compared > 0))
            {
                newest = release;
            }
        }

        return newest is null
            ? GitHubReleaseLookup.Failed(new GitHubApiError(
                GitHubApiErrorKind.NotFound,
                $"{ProductInfo.UpdateRepository} has no published release on the {channel} channel."))
            : GitHubReleaseLookup.Found(newest);
    }

    private static (string Owner, string Repository) SplitRepository()
    {
        var slash = ProductInfo.UpdateRepository.IndexOf('/', StringComparison.Ordinal);
        return (ProductInfo.UpdateRepository[..slash], ProductInfo.UpdateRepository[(slash + 1)..]);
    }
}