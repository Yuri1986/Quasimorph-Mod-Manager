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
/// <see cref="IGitHubReleaseClient" /> (drafts never: the highest version among the listed releases that
/// <see cref="IUpdateChannelPolicy" /> finds eligible), compares its tag with the running version, and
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
        if (lookup is NewestRelease.NoneOnChannel)
        {
            // No release the channel could offer is published (with the fallbacks, no release of any known kind).
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("No QMM release is published on the {Channel} channel yet (running {Version})", channel, current);
            }

            return SelfUpdateCheckResult.NoReleaseOnChannel(current);
        }

        if (lookup is NewestRelease.Failed { Error: var error })
        {
            _logger.LogWarning("Couldn't check for QMM updates: {Error}", error.Message);
            return SelfUpdateCheckResult.Failed(current, error.Message);
        }

        var release = ((NewestRelease.Found)lookup).Release;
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

    // The highest eligible version among the listed releases, so a release candidate published after a developer build
    // doesn't hide it, and the other way round.
    // A failed request (also a repository GitHub doesn't find) is Failed; only a list without an eligible release is
    // NoneOnChannel.
    private async Task<NewestRelease> FindNewestAsync(QmmUpdateChannel channel, CancellationToken cancellationToken)
    {
        var (owner, repository) = SplitRepository();
        var list = await _releases.ListReleasesAsync(owner, repository, ReleasesPageSize, cancellationToken).ConfigureAwait(false);
        if (!list.IsSuccess)
        {
            return new NewestRelease.Failed(list.Error);
        }

        var eligible = _channels.Eligible(channel, list.Releases.Select(release => release.TagName)).ToHashSet(StringComparer.Ordinal);
        GitHubRelease? newest = null;
        foreach (var release in list.Releases.Where(release => eligible.Contains(release.TagName)))
        {
            if (newest is null || (_comparer.TryCompare(release.TagName, newest.TagName, out var compared) && compared > 0))
            {
                newest = release;
            }
        }

        return newest is null ? new NewestRelease.NoneOnChannel() : new NewestRelease.Found(newest);
    }

    private static (string Owner, string Repository) SplitRepository()
    {
        var slash = ProductInfo.UpdateRepository.IndexOf('/', StringComparison.Ordinal);
        return (ProductInfo.UpdateRepository[..slash], ProductInfo.UpdateRepository[(slash + 1)..]);
    }

    // Used only by this class: what looking for the newest eligible release found.
    private abstract record NewestRelease
    {
        public sealed record Found(GitHubRelease Release) : NewestRelease;

        public sealed record NoneOnChannel : NewestRelease;

        public sealed record Failed(GitHubApiError Error) : NewestRelease;
    }
}