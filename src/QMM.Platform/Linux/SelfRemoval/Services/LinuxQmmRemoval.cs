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
public sealed class LinuxQmmRemoval(
    IDesktopIntegration desktopIntegration,
    IFileSystem fileSystem,
    ISystemEnvironment environment,
    ApplicationExecutable executable,
    IAppDataPaths paths,
    IAppDataLocation location,
    ILogger<LinuxQmmRemoval> logger) : IQmmRemoval
{
    /// <inheritdoc />
    public QmmRemovalOptions GetOptions()
    {
        var appImage = AppImageFile();
        return new QmmRemovalOptions(
            QmmRemovalKind.InApp,
            appImage ?? Path.GetDirectoryName(executable.Path) ?? executable.Path,
            DefaultDataFolder(),
            appImage);
    }

    /// <inheritdoc />
    public async Task RemoveAsync(QmmRemovalRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var options = GetOptions();

        await desktopIntegration.ApplyAsync(DesktopIntegrationState.None, cancellationToken);

        if (request.DeleteData && options.DataFolder is { } dataFolder && fileSystem.Directory.Exists(dataFolder))
        {
            fileSystem.Directory.Delete(dataFolder, recursive: true);
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Deleted QMM's data folder {Folder}", dataFolder);
            }
        }

        if (request.DeleteAppImage && options.AppImageFile is { } appImage)
        {
            fileSystem.File.Delete(appImage);
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Deleted the AppImage {File}", appImage);
            }
        }
    }

    private string? AppImageFile() =>
        environment.GetEnvironmentVariable("APPIMAGE") is { Length: > 0 } path
            && Path.IsPathFullyQualified(path)
            && fileSystem.File.Exists(path)
            ? path
            : null;

    private string? DefaultDataFolder()
    {
        var defaultRoot = location.GetDefaultRoot();
        return string.Equals(
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(paths.Root)),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(defaultRoot)),
            StringComparison.Ordinal)
            ? defaultRoot
            : null;
    }
}