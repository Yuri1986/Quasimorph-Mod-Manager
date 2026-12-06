using System.IO.Abstractions;
using System.Runtime.Versioning;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.DesktopIntegration.Abstractions;
using QMM.Core.DesktopIntegration.Models;
using QMM.Core.Host.Abstractions;
using QMM.Core.SelfRemoval.Abstractions;
using QMM.Core.SelfRemoval.Models;

namespace QMM.Platform.Linux.SelfRemoval.Services;

/// <summary>
/// <see cref="IQmmRemoval" /> on Linux, where nothing was installed: removes QMM's application-menu entry and desktop
/// shortcut, then, if asked, the default <c>&lt;AppData&gt;</c> folder and the AppImage file (<c>$APPIMAGE</c>). A
/// running AppImage can be deleted: its mount stays until QMM exits. The tar.gz folder is left to the user.
/// </summary>
[UnsupportedOSPlatform("windows")]
public sealed class LinuxQmmRemoval : IQmmRemoval
{
    private readonly IDesktopIntegration _desktopIntegration;
    private readonly IFileSystem _fileSystem;
    private readonly ISystemEnvironment _environment;
    private readonly ApplicationExecutable _executable;
    private readonly IAppDataPaths _paths;
    private readonly IAppDataLocation _location;
    private readonly ILogger<LinuxQmmRemoval> _logger;

    public LinuxQmmRemoval(
        IDesktopIntegration desktopIntegration,
        IFileSystem fileSystem,
        ISystemEnvironment environment,
        ApplicationExecutable executable,
        IAppDataPaths paths,
        IAppDataLocation location,
        ILogger<LinuxQmmRemoval> logger)
    {
        ArgumentNullException.ThrowIfNull(desktopIntegration);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(executable);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(logger);
        _desktopIntegration = desktopIntegration;
        _fileSystem = fileSystem;
        _environment = environment;
        _executable = executable;
        _paths = paths;
        _location = location;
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

        if (request.DeleteData && options.DataFolder is { } dataFolder && _fileSystem.Directory.Exists(dataFolder))
        {
            _fileSystem.Directory.Delete(dataFolder, recursive: true);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Deleted QMM's data folder {Folder}", dataFolder);
            }
        }

        if (request.DeleteAppImage && options.AppImageFile is { } appImage)
        {
            _fileSystem.File.Delete(appImage);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Deleted the AppImage {File}", appImage);
            }
        }
    }

    private string? AppImageFile() =>
        _environment.GetEnvironmentVariable("APPIMAGE") is { Length: > 0 } path
            && Path.IsPathFullyQualified(path)
            && _fileSystem.File.Exists(path)
            ? path
            : null;

    private string? DefaultDataFolder()
    {
        var defaultRoot = _location.GetDefaultRoot();
        return string.Equals(
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(_paths.Root)),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(defaultRoot)),
            StringComparison.Ordinal)
            ? defaultRoot
            : null;
    }
}