using System.Globalization;
using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Exceptions;
using QMM.Core.GitHub.Models;
using QMM.Core.Import.Abstractions;
using QMM.Core.Import.Exceptions;
using QMM.Core.Import.Models;
using QMM.Core.Library.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubReleasePackageFetcher" />: the file from <see cref="IGitHubTargetChooser" />, the download through
/// <see cref="IGitHubDownloader" /> into a folder from <see cref="IStagingArea" />, and <see cref="IImportPreparer" />
/// for safe extraction and mod discovery.
/// </summary>
public sealed class GitHubReleasePackageFetcher : IGitHubReleasePackageFetcher
{
    /// <summary>
    /// The error of a source archive without <c>modmanifest.json</c> (spec "From GitHub", Pick the asset).
    /// </summary>
    public const string NeedsBuildingReason =
        "The repository's source archive has no modmanifest.json. Most mod repositories hold source code that needs "
        + "building; this only works when the repository contains a built mod (a modmanifest.json next to the DLLs).";

    private readonly IGitHubTargetChooser _chooser;
    private readonly IGitHubDownloader _downloader;
    private readonly IStagingArea _staging;
    private readonly IImportPreparer _preparer;
    private readonly IFileSystem _fileSystem;
    private readonly ILogger<GitHubReleasePackageFetcher> _logger;

    public GitHubReleasePackageFetcher(
        IGitHubTargetChooser chooser,
        IGitHubDownloader downloader,
        IStagingArea staging,
        IImportPreparer preparer,
        IFileSystem fileSystem,
        ILogger<GitHubReleasePackageFetcher> logger)
    {
        ArgumentNullException.ThrowIfNull(chooser);
        ArgumentNullException.ThrowIfNull(downloader);
        ArgumentNullException.ThrowIfNull(staging);
        ArgumentNullException.ThrowIfNull(preparer);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(logger);
        _chooser = chooser;
        _downloader = downloader;
        _staging = staging;
        _preparer = preparer;
        _fileSystem = fileSystem;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<GitHubInstallOutcome> FetchAndInstallAsync(
        string name,
        GitHubModSource source,
        GitHubRelease release,
        string? failureLabel,
        Func<GitHubModSource, ImportPackage, Task<GitHubInstallOutcome>> installMods,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(release);
        ArgumentNullException.ThrowIfNull(installMods);
        var choice = await _chooser.ChooseAsync(name, source.Repo, release, source.AssetPattern).ConfigureAwait(false);
        if (!choice.IsChosen)
        {
            return GitHubInstallOutcome.Cancelled(release.TagName);
        }

        var target = choice.Target;
        string Labelled(string error) => failureLabel is null ? error : $"{failureLabel}: {error}";

        var downloadFolder = _staging.CreateFolder();
        ImportPackage package;
        try
        {
            var file = _fileSystem.Path.Combine(downloadFolder, target.FileName);
            await _downloader.DownloadAsync(target.Url, file, new DownloadProgress(progress, $"{name} {release.TagName}"), cancellationToken).ConfigureAwait(false);
            progress?.Report($"Extracting {target.FileName}");
            package = await _preparer.PrepareArchiveAsync(file, cancellationToken).ConfigureAwait(false);
        }
        catch (GitHubDownloadException exception)
        {
            _logger.LogError(exception, "Couldn't download {Repository} {Tag}", name, release.TagName);
            return GitHubInstallOutcome.Failed(Labelled(exception.Message), release.TagName);
        }
        catch (ModImportException exception)
        {
            _logger.LogError(exception, "Couldn't extract {Repository} {Tag}", name, release.TagName);
            var noManifest = exception.Reason == ModImportFailure.NoManifest;
            return GitHubInstallOutcome.Failed(
                Labelled(target.IsZipball && noManifest ? NeedsBuildingReason : exception.Message),
                release.TagName);
        }
        finally
        {
            await _staging.DeleteFolderAsync(downloadFolder).ConfigureAwait(false);
        }

        try
        {
            var recorded = source with
            {
                AssetPattern = target.AssetPattern,
                Tag = release.TagName,
                PublishedAt = release.PublishedAt,
            };
            return await installMods(recorded, package).ConfigureAwait(false);
        }
        finally
        {
            await _staging.DeleteFolderAsync(package.StagingFolder).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Turns byte counts into "Downloading owner/repo tag: 40 %" steps, reported only when the percentage changes.
    /// </summary>
    private sealed class DownloadProgress : IProgress<GitHubDownloadProgress>
    {
        private long _last = -1;

        private readonly IProgress<string>? _progress;
        private readonly string _label;

        public DownloadProgress(IProgress<string>? progress, string label)
        {
            ArgumentNullException.ThrowIfNull(label);
            _progress = progress;
            _label = label;
        }

        public void Report(GitHubDownloadProgress value)
        {
            if (_progress is null)
            {
                return;
            }

            if (value.Total is not > 0)
            {
                if (_last < 0)
                {
                    _last = 0;
                    _progress.Report($"Downloading {_label}");
                }

                return;
            }

            var percent = value.Received * 100 / value.Total.Value;
            if (percent != _last)
            {
                _last = percent;
                _progress.Report(string.Create(CultureInfo.InvariantCulture, $"Downloading {_label}: {percent} %"));
            }
        }
    }
}