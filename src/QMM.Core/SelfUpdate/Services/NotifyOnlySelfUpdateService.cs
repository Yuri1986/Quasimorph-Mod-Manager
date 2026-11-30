using Microsoft.Extensions.Logging;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.SelfUpdate.Abstractions;
using QMM.Core.SelfUpdate.Models;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Versioning.Abstractions;

namespace QMM.Core.SelfUpdate.Services;

/// <summary>
/// <see cref="ISelfUpdateService" /> for copies Velopack didn't install (the plain archives): it reads the newest
/// release of <see cref="ProductInfo.UpdateRepository" /> through <see cref="IGitHubReleaseClient" /> (drafts never,
/// pre-releases only when asked), compares its tag with the running version, and "Update now" opens the release page.
/// No eligible release yet counts as up to date. It never touches a file. Without a stored GitHub token the request is
/// anonymous.
/// </summary>
public sealed class NotifyOnlySelfUpdateService(
    IGitHubReleaseClient releases,
    IVersionProvider version,
    ISemanticVersionComparer comparer,
    IShellLauncher shell,
    ILogger<NotifyOnlySelfUpdateService> logger) : ISelfUpdateService
{
    /// <inheritdoc />
    public async Task<SelfUpdateCheckResult> CheckAsync(bool includePrereleases, CancellationToken cancellationToken = default)
    {
        var current = version.InformationalVersion;
        var (owner, repository) = SplitRepository();
        var lookup = await releases.GetReleaseAsync(owner, repository, tag: null, includePrereleases, cancellationToken);
        if (lookup.Error is { Kind: GitHubApiErrorKind.NotFound })
        {
            // No published release yet (or, with pre-releases off, only pre-releases): nothing to offer.
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("QMM {Version} is up to date: no eligible release is published", current);
            }

            return SelfUpdateCheckResult.UpToDate(current);
        }

        if (!lookup.IsSuccess)
        {
            logger.LogWarning("Couldn't check for QMM updates: {Error}", lookup.Error.Message);
            return SelfUpdateCheckResult.Failed(current, lookup.Error.Message);
        }

        var release = lookup.Release;
        if (!comparer.TryCompare(release.TagName, current, out var compared))
        {
            logger.LogWarning(
                "Couldn't compare QMM's newest release {Tag} with the running version {Version}",
                release.TagName,
                current);
            return SelfUpdateCheckResult.Failed(
                current,
                $"QMM's newest release is tagged \"{release.TagName}\", which isn't a version QMM can compare with {current}.");
        }

        if (compared <= 0)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("QMM {Version} is up to date (newest release {Tag})", current, release.TagName);
            }

            return SelfUpdateCheckResult.UpToDate(current);
        }

        var newVersion = release.TagName.TrimStart('v', 'V');
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("QMM {NewVersion} is available (running {Version}, manual copy)", newVersion, current);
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
        bool includePrereleases,
        IProgress<int>? progress,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offer);
        await shell.OpenUrlAsync(offer.ReleasePage, cancellationToken);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Opened the release page of QMM {NewVersion}: {Page}", offer.NewVersion, offer.ReleasePage);
        }

        return SelfUpdateOutcome.ReleasePageOpened;
    }

    private static (string Owner, string Repository) SplitRepository()
    {
        var slash = ProductInfo.UpdateRepository.IndexOf('/', StringComparison.Ordinal);
        return (ProductInfo.UpdateRepository[..slash], ProductInfo.UpdateRepository[(slash + 1)..]);
    }
}