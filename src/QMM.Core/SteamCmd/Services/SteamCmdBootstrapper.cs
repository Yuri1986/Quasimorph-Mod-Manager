using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdBootstrapper" />: download, extract, mark executable, then <c>steamcmd +quit</c>. The archive
/// is downloaded into the SteamCMD folder and deleted afterwards. SteamCMD gets a second
/// <c>+quit</c> run when the first one doesn't exit with 0 (steamcmd.exe exits with 7 after updating itself); only an
/// exit code of 0 counts as installed, and a missing-library failure carries the OS's hint.
/// </summary>
public sealed class SteamCmdBootstrapper(
    IFileSystem fileSystem,
    ISteamCmdPlatform platform,
    ISteamCmdArchiveDownloader downloader,
    ISteamCmdArchiveExtractor extractor,
    IExecutableFileMarker executableMarker,
    ISteamCmdProcess steamCmd,
    ILogger<SteamCmdBootstrapper> logger) : ISteamCmdBootstrapper
{
    /// <inheritdoc />
    public async Task<SteamCmdBootstrapResult> BootstrapAsync(
        string folder,
        IProgress<SteamCmdBootstrapProgress>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(folder);

        if (!fileSystem.Path.IsPathFullyQualified(folder))
        {
            return Failed($"SteamCMD folder: {folder} isn't an absolute path");
        }

        var archive = fileSystem.Path.Combine(folder, "qmm-download-" + fileSystem.Path.GetFileName(platform.ArchiveUri.AbsolutePath));
        try
        {
            fileSystem.Directory.CreateDirectory(folder);

            progress?.Report(new SteamCmdBootstrapProgress(SteamCmdBootstrapStage.Downloading, null));
            await downloader.DownloadAsync(
                    archive,
                    new StageProgress(progress, SteamCmdBootstrapStage.Downloading),
                    cancellationToken)
                .ConfigureAwait(false);

            progress?.Report(new SteamCmdBootstrapProgress(SteamCmdBootstrapStage.Extracting, null));
            var executables = await extractor.ExtractAsync(archive, folder, cancellationToken).ConfigureAwait(false);

            var executable = fileSystem.Path.Combine(folder, platform.ExecutableName);
            if (!fileSystem.File.Exists(executable))
            {
                return Failed($"The SteamCMD archive doesn't contain {platform.ExecutableName}.");
            }

            foreach (var path in executables.Append(executable).Distinct(StringComparer.Ordinal))
            {
                executableMarker.MarkExecutable(path);
            }
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Couldn't download SteamCMD");
            return Failed($"SteamCMD couldn't be downloaded: {exception.Message}");
        }
        catch (SteamCmdArchiveException exception)
        {
            logger.LogError(exception, "Couldn't extract SteamCMD");
            return Failed(exception.Message);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogError(exception, "Couldn't install SteamCMD into {Folder}", folder);
            return Failed($"SteamCMD couldn't be installed into {folder}: {exception.Message}");
        }
        finally
        {
            DeleteArchive(archive);
        }

        progress?.Report(new SteamCmdBootstrapProgress(SteamCmdBootstrapStage.Updating, null));
        var run = await steamCmd.RunAsync(folder, ["+quit"], null, cancellationToken).ConfigureAwait(false);
        if (run.Problem is not null)
        {
            return new SteamCmdBootstrapResult(run.Problem);
        }

        if (run.ExitCode != 0)
        {
            // steamcmd.exe ends its self-update with exit code 7 and needs a second start (seen on windows-latest).
            logger.LogWarning("SteamCMD's first run exited with code {ExitCode}; running it once more", run.ExitCode);
            run = await steamCmd.RunAsync(folder, ["+quit"], null, cancellationToken).ConfigureAwait(false);
            if (run.Problem is not null)
            {
                return new SteamCmdBootstrapResult(run.Problem);
            }

            if (run.ExitCode != 0)
            {
                logger.LogError("SteamCMD's second run exited with code {ExitCode}", run.ExitCode);
                return Failed($"SteamCMD's first update failed (exit code {run.ExitCode}). Its output is in the log.");
            }
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Installed SteamCMD in {Folder}", folder);
        }

        return new SteamCmdBootstrapResult(null);
    }

    private static SteamCmdBootstrapResult Failed(string message) => new(new SteamCmdProblem(message));

    private void DeleteArchive(string archive)
    {
        try
        {
            if (fileSystem.File.Exists(archive))
            {
                fileSystem.File.Delete(archive);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Couldn't delete the downloaded archive {Path}", archive);
        }
    }

    /// <summary>
    /// Turns the downloader's fraction into progress of one stage.
    /// </summary>
    private sealed class StageProgress(IProgress<SteamCmdBootstrapProgress>? target, SteamCmdBootstrapStage stage)
        : IProgress<double?>
    {
        public void Report(double? value) => target?.Report(new SteamCmdBootstrapProgress(stage, value));
    }
}