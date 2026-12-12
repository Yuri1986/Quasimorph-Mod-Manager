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
    private readonly IGitHubDownloadProgressFactory _downloadProgress;
    private readonly IStagingArea _staging;
    private readonly IImportPreparer _preparer;
    private readonly IFileSystem _fileSystem;
    private readonly ILogger<GitHubReleasePackageFetcher> _logger;

    public GitHubReleasePackageFetcher(
        IGitHubTargetChooser chooser,
        IGitHubDownloader downloader,
        IGitHubDownloadProgressFactory downloadProgress,
        IStagingArea staging,
        IImportPreparer preparer,
        IFileSystem fileSystem,
        ILogger<GitHubReleasePackageFetcher> logger)
    {
        ArgumentNullException.ThrowIfNull(chooser);
        ArgumentNullException.ThrowIfNull(downloader);
        ArgumentNullException.ThrowIfNull(downloadProgress);
        ArgumentNullException.ThrowIfNull(staging);
        ArgumentNullException.ThrowIfNull(preparer);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(logger);
        _chooser = chooser;
        _downloader = downloader;
        _downloadProgress = downloadProgress;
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
        var choice = await _chooser.ChooseAsync(name, source.Repo, release, GitHubAssetChoice.Parse(source.AssetPattern)).ConfigureAwait(false);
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
            await _downloader.DownloadAsync(target.Url, file, _downloadProgress.Create(progress, $"{name} {release.TagName}"), cancellationToken).ConfigureAwait(false);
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
                Labelled(target.AssetChoice.IsZipball && noManifest ? NeedsBuildingReason : exception.Message),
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
                AssetPattern = target.AssetChoice.ToString(),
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
}