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

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubReleaseInstaller" />: the release from <see cref="IGitHubReleaseClient" />, the file from
/// <see cref="IGitHubAssetSelector" /> (asking through <see cref="IGitHubChoices" /> only when the remembered pattern
/// doesn't pick one), the download into a staging folder, <see cref="IImportPreparer" /> for safe extraction and mod
/// discovery, then <see cref="IModInstaller" /> for each chosen mod. Both staging folders are deleted whatever
/// happens.
/// </summary>
public sealed class GitHubReleaseInstaller(
    IGitHubReleaseClient client,
    IGitHubAssetSelector selector,
    IGitHubChoices choices,
    IGitHubDownloader downloader,
    IStagingArea staging,
    IImportPreparer preparer,
    IModInstaller installer,
    IFileSystem fileSystem,
    ILogger<GitHubReleaseInstaller> logger) : IGitHubReleaseInstaller
{
    /// <summary>
    /// The error of a source archive without <c>modmanifest.json</c> (spec "From GitHub", Pick the asset).
    /// </summary>
    public const string NeedsBuildingReason =
        "The repository's source archive has no modmanifest.json. Most mod repositories hold source code that needs "
        + "building; this only works when the repository contains a built mod (a modmanifest.json next to the DLLs).";

    /// <inheritdoc />
    public async Task<GitHubInstallOutcome> InstallAsync(
        GitHubModSource source,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);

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
            return GitHubInstallOutcome.Failed(lookup.Error.Message);
        }

        var release = lookup.Release;
        var target = await ChooseTargetAsync(name, source, release);
        if (target is null)
        {
            return GitHubInstallOutcome.Cancelled(release.TagName);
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
            return GitHubInstallOutcome.Failed(exception.Message, release.TagName);
        }
        catch (ModImportException exception)
        {
            logger.LogError(exception, "Couldn't extract {Repository} {Tag}", name, release.TagName);
            var noManifest = exception.Message == $"No modmanifest.json found in {target.FileName}.";
            return GitHubInstallOutcome.Failed(target.IsZipball && noManifest ? NeedsBuildingReason : exception.Message, release.TagName);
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
            return await InstallModsAsync(name, recorded, package, progress, cancellationToken);
        }
        finally
        {
            staging.DeleteFolder(package.StagingFolder);
        }
    }

    private async Task<GitHubDownloadTarget?> ChooseTargetAsync(string name, GitHubModSource source, GitHubRelease release)
    {
        var selection = selector.Select(release, source.AssetPattern);
        return selection.Asset is { } asset
            ? selector.ForAsset(asset)
            : selection.UseZipball && release.ZipballUrl is not null
            ? selector.ForZipball(source.Repo, release)
            : selection.Candidates.Count > 1
            ? await choices.ChooseAssetAsync(name, release, selection.Candidates) is { } chosen
                ? selector.ForAsset(chosen)
                : null
            : release.ZipballUrl is not null && await choices.ConfirmZipballAsync(name, release)
            ? selector.ForZipball(source.Repo, release)
            : null;
    }

    private async Task<GitHubInstallOutcome> InstallModsAsync(
        string name,
        GitHubModSource recorded,
        ImportPackage package,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var selected = await choices.SelectModsAsync(package);
        if (selected.Count == 0)
        {
            return GitHubInstallOutcome.Cancelled(recorded.Tag);
        }

        var installed = new List<string>();
        var warnings = new List<string>();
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
                    warnings.AddRange(result.Warnings);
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
            return new GitHubInstallOutcome(InstallOutcomeStatus.Failed, installed, string.Join(" ", errors), warnings, recorded.Tag);
        }

        if (installed.Count == 0)
        {
            return GitHubInstallOutcome.Cancelled(recorded.Tag);
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Installed {Repository} {Tag}: {Mods}", name, recorded.Tag, installed);
        }

        return new GitHubInstallOutcome(InstallOutcomeStatus.Installed, installed, null, warnings, recorded.Tag);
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