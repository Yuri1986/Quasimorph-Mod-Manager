using System.IO.Abstractions;
using System.Runtime.Versioning;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.DesktopIntegration.Abstractions;
using QMM.Core.DesktopIntegration.Models;
using QMM.Core.Host.Abstractions;
using QMM.Core.SelfRemoval.Abstractions;
using QMM.Core.SelfRemoval.Exceptions;
using QMM.Core.SelfRemoval.Models;

namespace QMM.Platform.Linux.SelfRemoval.Services;

/// <summary>
/// <see cref="IQmmRemoval" /> on Linux, where nothing was installed: removes QMM's application-menu entry and desktop
/// shortcut, then, if asked, the default <c>&lt;AppData&gt;</c> folder and the AppImage file (<c>$APPIMAGE</c>). A
/// running AppImage can be deleted: its mount stays until QMM exits. The tar.gz folder is left to the user. The deletes
/// run on the thread pool; once the entries are gone, a delete that fails doesn't stop the next, and
/// <see cref="QmmRemovalIncompleteException" /> names what remains.
/// </summary>
[UnsupportedOSPlatform("windows")]
public sealed class LinuxQmmRemoval : IQmmRemoval
{
    private readonly IDesktopIntegration _desktopIntegration;
    private readonly IFileSystem _fileSystem;
    private readonly IRunningAppImage _appImage;
    private readonly ApplicationExecutable _executable;
    private readonly IAppDataPaths _paths;
    private readonly ILogger<LinuxQmmRemoval> _logger;

    public LinuxQmmRemoval(
        IDesktopIntegration desktopIntegration,
        IFileSystem fileSystem,
        IRunningAppImage appImage,
        ApplicationExecutable executable,
        IAppDataPaths paths,
        ILogger<LinuxQmmRemoval> logger)
    {
        ArgumentNullException.ThrowIfNull(desktopIntegration);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(appImage);
        ArgumentNullException.ThrowIfNull(executable);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(logger);
        _desktopIntegration = desktopIntegration;
        _fileSystem = fileSystem;
        _appImage = appImage;
        _executable = executable;
        _paths = paths;
        _logger = logger;
    }

    /// <inheritdoc />
    public QmmRemovalOptions GetOptions()
    {
        var appImage = AppImageFile();
        return new QmmRemovalOptions(
            QmmRemovalKind.InApp,
            appImage ?? Path.GetDirectoryName(_executable.Path) ?? _executable.Path,
            DefaultDataFolder(),
            appImage);
    }

    /// <inheritdoc />
    public async Task RemoveAsync(QmmRemovalRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var options = GetOptions();

        await _desktopIntegration.ApplyAsync(DesktopIntegrationState.None, cancellationToken).ConfigureAwait(false);

        // The entries are gone now. Each delete below runs on the pool (a recursive delete of <AppData> can take a
        // while), and one that fails doesn't stop the next: the user is told what remains.
        var remaining = new List<string>();
        Exception? firstFailure = null;
        if (request.DeleteData && options.DataFolder is { } dataFolder)
        {
            if (await TryDeleteAsync(dataFolder, DeleteDataFolder, cancellationToken).ConfigureAwait(false) is { } failure)
            {
                remaining.Add(dataFolder);
                firstFailure = failure;
            }
            else if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Deleted QMM's data folder {Folder}", dataFolder);
            }
        }

        if (request.DeleteAppImage && options.AppImageFile is { } appImage)
        {
            if (await TryDeleteAsync(appImage, _fileSystem.File.Delete, cancellationToken).ConfigureAwait(false) is { } failure)
            {
                remaining.Add(appImage);
                firstFailure ??= failure;
            }
            else if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Deleted the AppImage {File}", appImage);
            }
        }

        if (firstFailure is not null)
        {
            throw new QmmRemovalIncompleteException(
                $"QMM's desktop entries are gone, but not everything could be deleted ({firstFailure.Message}). "
                + $"Delete what remains yourself:\n{string.Join('\n', remaining)}",
                firstFailure);
        }
    }

    // Runs delete on the pool after checking the token; returns its I/O failure, or null when it went through.
    private static async Task<Exception?> TryDeleteAsync(string path, Action<string> delete, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            await Task.Run(() => delete(path), cancellationToken).ConfigureAwait(false);
            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return exception;
        }
    }

    private void DeleteDataFolder(string folder)
    {
        if (_fileSystem.Directory.Exists(folder))
        {
            _fileSystem.Directory.Delete(folder, recursive: true);
        }
    }

    private string? AppImageFile() =>
        _appImage.FilePath is { } path && _fileSystem.File.Exists(path) ? path : null;

    private string? DefaultDataFolder() => _paths.IsDefaultRoot ? _paths.Root : null;
}