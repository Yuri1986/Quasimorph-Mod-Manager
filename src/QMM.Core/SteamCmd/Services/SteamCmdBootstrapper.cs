using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdBootstrapper" />: download, verify, extract, mark executable, then <c>steamcmd +quit</c>
/// through <see cref="ISteamCmdSelfUpdater" />. The archive is downloaded into the SteamCMD folder and deleted
/// afterwards; it is verified before anything is extracted, so a bad download leaves an existing SteamCMD untouched.
/// Only an exit code of 0 counts as installed, and a missing-library failure carries the OS's hint.
/// </summary>
public sealed class SteamCmdBootstrapper : ISteamCmdBootstrapper
{
    private readonly IFileSystem _fileSystem;
    private readonly SteamCmdPlatform _platform;
    private readonly ISteamCmdArchiveDownloader _downloader;
    private readonly ISteamCmdArchiveExtractor _extractor;
    private readonly ISteamCmdArchiveVerifier _verifier;
    private readonly IExecutableFileMarker _executableMarker;
    private readonly ISteamCmdSelfUpdater _selfUpdater;
    private readonly ILogger<SteamCmdBootstrapper> _logger;

    public SteamCmdBootstrapper(
        IFileSystem fileSystem,
        SteamCmdPlatform platform,
        ISteamCmdArchiveDownloader downloader,
        ISteamCmdArchiveExtractor extractor,
        ISteamCmdArchiveVerifier verifier,
        IExecutableFileMarker executableMarker,
        ISteamCmdSelfUpdater selfUpdater,
        ILogger<SteamCmdBootstrapper> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(platform);
        ArgumentNullException.ThrowIfNull(downloader);
        ArgumentNullException.ThrowIfNull(extractor);
        ArgumentNullException.ThrowIfNull(verifier);
        ArgumentNullException.ThrowIfNull(executableMarker);
        ArgumentNullException.ThrowIfNull(selfUpdater);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _platform = platform;
        _downloader = downloader;
        _extractor = extractor;
        _verifier = verifier;
        _executableMarker = executableMarker;
        _selfUpdater = selfUpdater;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<SteamCmdBootstrapResult> BootstrapAsync(
        string folder,
        IProgress<SteamCmdBootstrapProgress>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(folder);

        if (!_fileSystem.Path.IsPathFullyQualified(folder))
        {
            return Failed($"SteamCMD folder: {folder} isn't an absolute path");
        }

        var archive = _fileSystem.Path.Combine(folder, "qmm-download-" + _fileSystem.Path.GetFileName(_platform.ArchiveUri.AbsolutePath));
        try
        {
            await InstallArchiveAsync(folder, archive, progress, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(exception, "Couldn't download SteamCMD");
            return Failed($"SteamCMD couldn't be downloaded: {exception.Message}");
        }
        catch (SteamCmdArchiveException exception)
        {
            _logger.LogError(exception, "The SteamCMD archive was rejected");
            return Failed(exception.Message);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Couldn't install SteamCMD into {Folder}", folder);
            return Failed($"SteamCMD couldn't be installed into {folder}: {exception.Message}");
        }
        finally
        {
            DeleteArchive(archive);
        }

        return await FirstUpdateAsync(folder, progress, cancellationToken).ConfigureAwait(false);
    }

    // Download, verify and extract the archive into the folder, then make its executables executable.
    private async Task InstallArchiveAsync(
        string folder,
        string archive,
        IProgress<SteamCmdBootstrapProgress>? progress,
        CancellationToken cancellationToken)
    {
        _fileSystem.Directory.CreateDirectory(folder);

        progress?.Report(new SteamCmdBootstrapProgress(SteamCmdBootstrapStage.Downloading, null));
        await _downloader.DownloadAsync(
                archive,
                new StageProgress(progress, SteamCmdBootstrapStage.Downloading),
                cancellationToken)
            .ConfigureAwait(false);

        progress?.Report(new SteamCmdBootstrapProgress(SteamCmdBootstrapStage.Verifying, null));
        await _verifier.VerifyAsync(archive, _platform.ExecutableName, cancellationToken).ConfigureAwait(false);

        progress?.Report(new SteamCmdBootstrapProgress(SteamCmdBootstrapStage.Extracting, null));
        var executables = await _extractor.ExtractAsync(archive, folder, cancellationToken).ConfigureAwait(false);

        // The verifier has checked that the archive holds the executable at its top level.
        var executable = _fileSystem.Path.Combine(folder, _platform.ExecutableName);
        foreach (var path in executables.Append(executable).Distinct(StringComparer.Ordinal))
        {
            _executableMarker.MarkExecutable(path);
        }
    }

    // SteamCMD's first run updates it; only then is it ready.
    private async Task<SteamCmdBootstrapResult> FirstUpdateAsync(
        string folder,
        IProgress<SteamCmdBootstrapProgress>? progress,
        CancellationToken cancellationToken)
    {
        progress?.Report(new SteamCmdBootstrapProgress(SteamCmdBootstrapStage.Updating, null));
        var run = await _selfUpdater.UpdateAsync(folder, cancellationToken).ConfigureAwait(false);
        if (run.Problem is not null)
        {
            return new SteamCmdBootstrapResult(run.Problem);
        }

        if (run.ExitCode != 0)
        {
            return Failed($"SteamCMD's first update failed (exit code {run.ExitCode}). Its output is in the log.");
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Installed SteamCMD in {Folder}", folder);
        }

        return new SteamCmdBootstrapResult(null);
    }

    private static SteamCmdBootstrapResult Failed(string message) => new(new SteamCmdProblem(message));

    private void DeleteArchive(string archive)
    {
        try
        {
            if (_fileSystem.File.Exists(archive))
            {
                _fileSystem.File.Delete(archive);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't delete the downloaded archive {Path}", archive);
        }
    }

    /// <summary>
    /// Turns the downloader's fraction into progress of one stage.
    /// </summary>
    private sealed class StageProgress : IProgress<double?>
    {
        private readonly IProgress<SteamCmdBootstrapProgress>? _target;
        private readonly SteamCmdBootstrapStage _stage;

        public StageProgress(IProgress<SteamCmdBootstrapProgress>? target, SteamCmdBootstrapStage stage)
        {
            _target = target;
            _stage = stage;
        }

        public void Report(double? value) => _target?.Report(new SteamCmdBootstrapProgress(_stage, value));
    }
}