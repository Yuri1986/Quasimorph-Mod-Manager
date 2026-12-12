using Microsoft.Extensions.Logging;

using QMM.App.SelfUpdate.Abstractions;
using QMM.App.SelfUpdate.Models;
using QMM.Core;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.SelfUpdate.Abstractions;
using QMM.Core.SelfUpdate.Models;
using QMM.Core.Settings.Models;
using QMM.Core.Versioning.Abstractions;

using Velopack;

namespace QMM.App.SelfUpdate.Services;

/// <summary>
/// <see cref="ISelfUpdateService" /> for copies Velopack installed: Velopack checks the release feed, downloads and
/// verifies the package, and applies it when QMM exits, then starts QMM again (ADR 0007). A downgrade is never offered,
/// and a channel without releases is reported as such.
/// The package carries no release notes (they are written when the GitHub release is created, after packing), so the
/// offer takes them from the GitHub release of its tag; without them the prompt says there are none.
/// </summary>
public sealed class VelopackSelfUpdateService : ISelfUpdateService
{
    private readonly IVelopackUpdateManager _manager;
    private readonly IGitHubReleaseClient _releases;
    private readonly IVersionProvider _version;
    private readonly IModPageLinks _pageLinks;
    private readonly ILogger<VelopackSelfUpdateService> _logger;

    public VelopackSelfUpdateService(
        IVelopackUpdateManager manager,
        IGitHubReleaseClient releases,
        IVersionProvider version,
        IModPageLinks pageLinks,
        ILogger<VelopackSelfUpdateService> logger)
    {
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(releases);
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(pageLinks);
        ArgumentNullException.ThrowIfNull(logger);
        _manager = manager;
        _releases = releases;
        _version = version;
        _pageLinks = pageLinks;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<SelfUpdateCheckResult> CheckAsync(QmmUpdateChannel channel, CancellationToken cancellationToken = default)
    {
        var current = _version.InformationalVersion;
        VelopackUpdateCheck check;
        try
        {
            check = await _manager.CheckForUpdatesAsync(channel).WaitAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "Couldn't check for QMM updates");
            return SelfUpdateCheckResult.Failed(current, Describe(exception));
        }

        if (check.IsChannelEmpty)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("No QMM release is published on the {Channel} channel yet (running {Version})", channel, current);
            }

            return SelfUpdateCheckResult.NoReleaseOnChannel(current);
        }

        var update = check.Update;
        if (update is null || update.IsDowngrade)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("QMM {Version} is up to date", current);
            }

            return SelfUpdateCheckResult.UpToDate(current);
        }

        var newVersion = update.TargetFullRelease.Version.ToString();
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("QMM {NewVersion} is available (running {Version}, Velopack install)", newVersion, current);
        }

        var tag = ProductInfo.ReleaseTagPrefix + newVersion;
        var notes = update.TargetFullRelease.NotesMarkdown;
        if (string.IsNullOrWhiteSpace(notes))
        {
            notes = await ReadGitHubNotesAsync(newVersion, tag, cancellationToken);
        }

        return SelfUpdateCheckResult.Available(new SelfUpdateOffer(
            current,
            newVersion,
            string.IsNullOrWhiteSpace(notes) ? null : notes,
            _pageLinks.GitHubReleasePage(ProductInfo.UpdateRepositoryOwner, ProductInfo.UpdateRepositoryName, tag),
            UpdatesInPlace: true));
    }

    /// <inheritdoc />
    public async Task<SelfUpdateOutcome> UpdateAsync(
        SelfUpdateOffer offer,
        QmmUpdateChannel channel,
        IProgress<int>? progress,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offer);

        // Ask again rather than keep the check's answer: the dialog may have been open for a while, and the feed's
        // answer carries the download addresses.
        var update = (await _manager.CheckForUpdatesAsync(channel).WaitAsync(cancellationToken)).Update;
        if (update is null || update.IsDowngrade)
        {
            throw new InvalidOperationException($"QMM {offer.NewVersion} is no longer offered by the release feed.");
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Downloading QMM {NewVersion}", update.TargetFullRelease.Version);
        }

        await _manager.DownloadUpdatesAsync(update, channel, percent => progress?.Report(percent), cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        _manager.ApplyOnExitAndRestart(update.TargetFullRelease);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("QMM {NewVersion} is downloaded; it is applied when QMM exits", update.TargetFullRelease.Version);
        }

        return SelfUpdateOutcome.Restarting;
    }

    // The release notes of the version's tag; null when GitHub can't be asked (the offer stands without notes).
    private async Task<string?> ReadGitHubNotesAsync(string newVersion, string tag, CancellationToken cancellationToken)
    {
        var lookup = await _releases.GetReleaseAsync(
            ProductInfo.UpdateRepositoryOwner,
            ProductInfo.UpdateRepositoryName,
            tag,
            GitHubReleaseChannel.IncludingPrereleases,
            cancellationToken);
        if (lookup.IsSuccess)
        {
            return lookup.Release.Body;
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Couldn't read the release notes of QMM {NewVersion}: {Error}", newVersion, lookup.Error.Message);
        }

        return null;
    }

    private static string Describe(Exception exception) => exception switch
    {
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.TooManyRequests } =>
            "GitHub's rate limit is used up; try again later. A GitHub token in Settings raises the limit.",
        HttpRequestException http => $"Couldn't reach GitHub: {http.Message}",
        _ => exception.Message,
    };
}