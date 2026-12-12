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
        GitHubModSource source,
        GitHubRelease release,
        string? failureLabel,
        Func<GitHubModSource, ImportPackage, Task<GitHubInstallOutcome>> installMods,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(release);
        ArgumentNullException.ThrowIfNull(installMods);
        var name = source.FullName;
        var choice = await _chooser.ChooseAsync(name, source.Repo, release, source.AssetPattern).ConfigureAwait(false);
        if (!choice.IsChosen)
        {
            return GitHubInstallOutcome.Cancelled(release.TagName);
        }

        var target = choice.Target;
        string Labelled(string error) => failureLabel is null ? error : $"{failureLabel}: {error}";

        string? downloadFolder = null;
        ImportPackage package;
        try
        {
            downloadFolder = _staging.CreateFolder();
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
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The staging folder couldn't be created, or the file couldn't be written or extracted (disk full, no
            // access): a file-system failure the downloader and the preparer don't turn into their own exceptions.
            _logger.LogError(exception, "Couldn't prepare or write the download of {Repository} {Tag}", name, release.TagName);
            return GitHubInstallOutcome.Failed(Labelled(exception.Message), release.TagName);
        }
        finally
        {
            if (downloadFolder is not null)
            {
                await _staging.DeleteFolderAsync(downloadFolder).ConfigureAwait(false);
            }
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
    /// Turns byte counts into "Downloading owner/repo tag: 40 % (1.2 of 3.0 MB)" steps, reported only when the
    /// percentage changes; without a size from GitHub, "Downloading owner/repo tag: 1.2 MB", reported when that text
    /// changes.
    /// </summary>
    private sealed class DownloadProgress : IProgress<GitHubDownloadProgress>
    {
        private const long Kilobyte = 1024;
        private const long Megabyte = 1024 * Kilobyte;

        private readonly IProgress<string>? _progress;
        private readonly string _label;
        private string? _last;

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

            string text;
            if (value.Total is > 0 and var total)
            {
                var percent = Math.Clamp(value.Received * 100 / total, 0, 100);
                text = string.Create(
                    CultureInfo.InvariantCulture,
                    $"Downloading {_label}: {percent} % ({Sizes(value.Received, total)})");
                if (_last is not null && _last.StartsWith(PercentPrefix(percent), StringComparison.Ordinal))
                {
                    return;
                }
            }
            else
            {
                text = value.Received > 0 ? $"Downloading {_label}: {Size(value.Received)}" : $"Downloading {_label}";
                if (text == _last)
                {
                    return;
                }
            }

            _last = text;
            _progress.Report(text);
        }

        private string PercentPrefix(long percent) =>
            string.Create(CultureInfo.InvariantCulture, $"Downloading {_label}: {percent} % ");

        // "1.2 of 3.0 MB", or "40 of 120 KB" for a file under a megabyte: both numbers in the file size's unit.
        private static string Sizes(long received, long total) => total < Megabyte
            ? string.Create(CultureInfo.InvariantCulture, $"{Kilobytes(received)} of {Kilobytes(total)} KB")
            : string.Create(CultureInfo.InvariantCulture, $"{Megabytes(received)} of {Megabytes(total)} MB");

        private static string Size(long bytes) => bytes < Megabyte
            ? string.Create(CultureInfo.InvariantCulture, $"{Kilobytes(bytes)} KB")
            : string.Create(CultureInfo.InvariantCulture, $"{Megabytes(bytes)} MB");

        private static long Kilobytes(long bytes) => (bytes + Kilobyte - 1) / Kilobyte;

        private static string Megabytes(long bytes) =>
            (bytes / (double)Megabyte).ToString("0.0", CultureInfo.InvariantCulture);
    }
}