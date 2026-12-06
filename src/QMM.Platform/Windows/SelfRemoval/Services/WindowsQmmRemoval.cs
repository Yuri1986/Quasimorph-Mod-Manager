using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Installer.Abstractions;
using QMM.Core.Installer.Models;
using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Core.SelfRemoval.Abstractions;
using QMM.Core.SelfRemoval.Models;

namespace QMM.Platform.Windows.SelfRemoval.Services;

/// <summary>
/// <see cref="IQmmRemoval" /> on Windows: a copy QMM's installer installed is removed by its uninstaller (which also
/// asks about the data, ADR 0014); a portable copy has nothing to uninstall, so the user deletes its folder.
/// </summary>
public sealed class WindowsQmmRemoval(
    IInstalledCopy installedCopy,
    IProcessStarter processes,
    IFileSystem fileSystem,
    ApplicationFolder applicationFolder,
    IAppDataPaths paths,
    IAppDataLocation location,
    ILogger<WindowsQmmRemoval> logger) : IQmmRemoval
{
    /// <inheritdoc />
    public QmmRemovalOptions GetOptions()
    {
        var dataFolder = DefaultDataFolder();
        return installedCopy.Find() is { UninstallerPath: { } uninstaller } installed && fileSystem.File.Exists(uninstaller)
            ? new QmmRemovalOptions(QmmRemovalKind.Uninstaller, installed.InstallLocation, dataFolder, null)
            : new QmmRemovalOptions(QmmRemovalKind.NotInstalled, PortableFolder(), dataFolder, null);
    }

    /// <inheritdoc />
    public async Task RemoveAsync(QmmRemovalRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (installedCopy.Find() is not { UninstallerPath: { } uninstaller })
        {
            return;
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Starting QMM's uninstaller {Uninstaller}", uninstaller);
        }

        // The uninstaller outlives QMM, so it is started detached; its exit isn't awaited and it isn't cancelled. Only a
        // failed start is reported. It waits (with Retry) until QMM has closed.
        try
        {
            using var started = await processes.StartAsync(new ProcessRequest(uninstaller, []), CancellationToken.None)
                .ConfigureAwait(false);
        }
        catch (ProcessStartException exception)
        {
            throw new IOException(exception.Message, exception);
        }
    }

    // A portable copy runs from <folder>\current next to Update.exe; the user deletes <folder>.
    private string PortableFolder()
    {
        var executableFolder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(applicationFolder.Path));
        var parent = Path.GetDirectoryName(executableFolder);
        return parent is not null && fileSystem.File.Exists(Path.Combine(parent, "Update.exe")) ? parent : executableFolder;
    }

    private string? DefaultDataFolder()
    {
        var defaultRoot = location.GetDefaultRoot();
        return string.Equals(
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(paths.Root)),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(defaultRoot)),
            StringComparison.OrdinalIgnoreCase)
            ? defaultRoot
            : null;
    }
}