using System.Globalization;
using System.IO.Abstractions;
using Microsoft.Extensions.Logging;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Exceptions;
using QMM.Core.GitHub.Models;
using QMM.Core.Import.Abstractions;
using QMM.Core.Import.Exceptions;
using QMM.Core.Import.Models;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Exceptions;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubQueueRunner" />: per entry, the release from <see cref="IGitHubReleaseClient" />, the file from
/// <see cref="IGitHubAssetSelector" /> (asking through <see cref="IGitHubChoices" /> only when the remembered pattern
/// doesn't pick one), the download into a staging folder, <see cref="IImportPreparer" /> for safe extraction and mod
/// discovery, then <see cref="IModInstaller" /> for each chosen mod. An entry that fails doesn't stop the others, and
/// both staging folders are deleted whatever happens.
/// </summary>
public sealed class GitHubQueueRunner(
    IDownloadQueue queue,
    IGitHubReleaseClient client,
    IGitHubAssetSelector selector,
    IGitHubChoices choices,
    IGitHubDownloader downloader,
    IStagingArea staging,
    IImportPreparer preparer,
    IModInstaller installer,
    IFileSystem fileSystem,
    ILogger<GitHubQueueRunner> logger) : IGitHubQueueRunner
{
    /// <summary>
    /// The error of a source archive without <c>modmanifest.json</c> (spec "From GitHub", Pick the asset).
    /// </summary>
    public const string NeedsBuildingReason =
        "The repository's source archive has no modmanifest.json. Most mod repositories hold source code that needs "
        + "building; this only works when the repository contains a built mod (a modmanifest.json next to the DLLs).";

    /// <inheritdoc />
    public async Task<QueueRunResult> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        await queue.LoadAsync(cancellationToken);
        var entries = queue.Entries.Where(entry => entry.Source is GitHubModSource).ToList();
        if (entries.Count == 0)
        {
            return QueueRunResult.Empty;
        }

        var run = new RunState();
        foreach (var entry in entries)
        {
            await RunEntryAsync(entry, (GitHubModSource)entry.Source, run, progress, cancellationToken);
        }

        return new QueueRunResult(run.Installed, run.Failures, run.Cancelled, run.Warnings);
    }

    private async Task RunEntryAsync(
        QueueEntry entry,
        GitHubModSource source,
        RunState run,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var name = $"{source.Owner}/{source.Repo}";
        progress?.Report($"Reading the release of {name}");
        var lookup = await client.GetReleaseAsync(
            source.Owner,
            source.Repo,
            source.Pinned ? source.Tag : null,
            source.IncludePrerelease,
            cancellationToken);
        if (!lookup.IsSuccess)
        {
            await FailAsync(entry, name, lookup.Error.Message, run);
            return;
        }

        var release = lookup.Release;
        var target = await ChooseTargetAsync(name, source, release);
        if (target is null)
        {
            await CancelAsync(entry, name, run);
            return;
        }

        var downloadFolder = staging.CreateFolder();
        ImportPackage package;
        try
        {
            var file = fileSystem.Path.Combine(downloadFolder, target.FileName);
            await downloader.DownloadAsync(target.Url, file, new DownloadProgress(progress, $"{name} {release.TagName}"), cancellationToken);
            progress?.Report($"Extracting {target.FileName}");
            package = await preparer.PrepareArchiveAsync(file, cancellationToken);
        }
        catch (GitHubDownloadException exception)
        {
            logger.LogError(exception, "Couldn't download {Repository} {Tag}", name, release.TagName);
            await FailAsync(entry, name, exception.Message, run);
            return;
        }
        catch (ModImportException exception)
        {
            logger.LogError(exception, "Couldn't extract {Repository} {Tag}", name, release.TagName);
            var noManifest = exception.Message == $"No modmanifest.json found in {target.FileName}.";
            await FailAsync(entry, name, target.IsZipball && noManifest ? NeedsBuildingReason : exception.Message, run);
            return;
        }
        finally
        {
            staging.DeleteFolder(downloadFolder);
        }

        try
        {
            var recorded = source with
            {
                AssetPattern = target.AssetPattern,
                Tag = release.TagName,
                PublishedAt = release.PublishedAt,
            };
            await InstallAsync(entry, name, recorded, package, run, progress, cancellationToken);
        }
        finally
        {
            staging.DeleteFolder(package.StagingFolder);
        }
    }

    private async Task<GitHubDownloadTarget?> ChooseTargetAsync(string name, GitHubModSource source, GitHubRelease release)
    {
        var selection = selector.Select(release, source.AssetPattern);
        if (selection.Asset is { } asset)
        {
            return selector.ForAsset(asset);
        }

        if (selection.UseZipball && release.ZipballUrl is not null)
        {
            return selector.ForZipball(source.Repo, release);
        }

        if (selection.Candidates.Count > 1)
        {
            return await choices.ChooseAssetAsync(name, release, selection.Candidates) is { } chosen
                ? selector.ForAsset(chosen)
                : null;
        }

        return release.ZipballUrl is not null && await choices.ConfirmZipballAsync(name, release)
            ? selector.ForZipball(source.Repo, release)
            : null;
    }

    private async Task InstallAsync(
        QueueEntry entry,
        string name,
        GitHubModSource recorded,
        ImportPackage package,
        RunState run,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var selected = await choices.SelectModsAsync(package);
        if (selected.Count == 0)
        {
            await CancelAsync(entry, name, run);
            return;
        }

        var installed = new List<string>();
        var errors = new List<string>();
        foreach (var root in selected)
        {
            var label = root.UniqueModName ?? root.RelativePath;
            progress?.Report($"Installing {label}");
            try
            {
                var result = await installer.InstallAsync(
                    new GitHubReleaseModSource(root.Path, recorded, package.Roots.Count == 1),
                    cancellationToken);
                if (result.Status == ModInstallStatus.Installed)
                {
                    installed.Add(label);
                    run.Warnings.AddRange(result.Warnings);
                }
            }
            catch (ModInstallException exception)
            {
                logger.LogError(exception, "Couldn't install {ModRoot} from {Repository}", label, name);
                errors.Add(selected.Count == 1 ? exception.Message : $"{label}: {exception.Message}");
            }
        }

        if (errors.Count > 0)
        {
            run.Installed.AddRange(installed);
            await FailAsync(entry, name, string.Join(" ", errors), run);
        }
        else if (installed.Count > 0)
        {
            await queue.RemoveAsync([entry.Key], CancellationToken.None);
            run.Installed.AddRange(installed);
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Installed {Repository} {Tag}: {Mods}", name, recorded.Tag, installed);
            }
        }
        else
        {
            await CancelAsync(entry, name, run);
        }
    }

    private async Task FailAsync(QueueEntry entry, string name, string error, RunState run)
    {
        logger.LogWarning("GitHub entry {QueueItem} failed: {Error}", name, error);
        run.Failures.Add(new QueueItemFailure(entry.DisplayTitle, error));
        await queue.MarkFailedAsync(entry.Key, error, CancellationToken.None);
    }

    private async Task CancelAsync(QueueEntry entry, string name, RunState run)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Cancelled installing {Repository}; it stays queued", name);
        }

        run.Cancelled.Add(entry.DisplayTitle);
        await queue.MarkQueuedAsync(entry.Key, CancellationToken.None);
    }

    /// <summary>
    /// What one run has done so far.
    /// </summary>
    private sealed class RunState
    {
        public List<string> Installed { get; } = [];

        public List<QueueItemFailure> Failures { get; } = [];

        public List<string> Cancelled { get; } = [];

        public List<string> Warnings { get; } = [];
    }

    /// <summary>
    /// Turns byte counts into "Downloading owner/repo tag: 40 %" steps, reported only when the percentage changes.
    /// </summary>
    private sealed class DownloadProgress(IProgress<string>? progress, string label) : IProgress<GitHubDownloadProgress>
    {
        private long _last = -1;

        public void Report(GitHubDownloadProgress value)
        {
            if (progress is null)
            {
                return;
            }

            if (value.Total is not > 0)
            {
                if (_last < 0)
                {
                    _last = 0;
                    progress.Report($"Downloading {label}");
                }

                return;
            }

            var percent = value.Received * 100 / value.Total.Value;
            if (percent != _last)
            {
                _last = percent;
                progress.Report(string.Create(CultureInfo.InvariantCulture, $"Downloading {label}: {percent} %"));
            }
        }
    }
}
