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
public sealed class WindowsQmmRemoval : IQmmRemoval
{
    private readonly IInstalledCopy _installedCopy;
    private readonly IProcessStarter _processes;
    private readonly IFileSystem _fileSystem;
    private readonly ApplicationFolder _applicationFolder;
    private readonly IAppDataPaths _paths;
    private readonly ILogger<WindowsQmmRemoval> _logger;

    public WindowsQmmRemoval(
        IInstalledCopy installedCopy,
        IProcessStarter processes,
        IFileSystem fileSystem,
        ApplicationFolder applicationFolder,
        IAppDataPaths paths,
        ILogger<WindowsQmmRemoval> logger)
    {
        ArgumentNullException.ThrowIfNull(installedCopy);
        ArgumentNullException.ThrowIfNull(processes);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(applicationFolder);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(logger);
        _installedCopy = installedCopy;
        _processes = processes;
        _fileSystem = fileSystem;
        _applicationFolder = applicationFolder;
        _paths = paths;
        _logger = logger;
    }

    /// <inheritdoc />
    public QmmRemovalOptions GetOptions()
    {
        var dataFolder = DefaultDataFolder();
        return _installedCopy.Find() is { UninstallerPath: { } uninstaller } installed && _fileSystem.File.Exists(uninstaller)
            ? new QmmRemovalOptions(QmmRemovalKind.Uninstaller, installed.InstallLocation, dataFolder, null)
            : new QmmRemovalOptions(QmmRemovalKind.NotInstalled, PortableFolder(), dataFolder, null);
    }

    /// <inheritdoc />
    public async Task RemoveAsync(QmmRemovalRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        // Returning quietly would read as "started" and close QMM with nothing removed (review PA-A2).
        if (_installedCopy.Find() is not { UninstallerPath: { } uninstaller } || !_fileSystem.File.Exists(uninstaller))
        {
            throw new IOException(
                "QMM's uninstaller can't be found anymore. Remove QMM through Installed apps in the Windows settings.");
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Starting QMM's uninstaller {Uninstaller}", uninstaller);
        }

        // The uninstaller outlives QMM, so it is started detached; its exit isn't awaited and it isn't cancelled. Only a
        // failed start is reported. It waits (with Retry) until QMM has closed.
        try
        {
            using var started = await _processes.StartAsync(new ProcessRequest(uninstaller, []), CancellationToken.None)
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
        var executableFolder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(_applicationFolder.Path));
        var parent = Path.GetDirectoryName(executableFolder);
        return parent is not null && _fileSystem.File.Exists(Path.Combine(parent, "Update.exe")) ? parent : executableFolder;
    }

    private string? DefaultDataFolder() => _paths.IsDefaultRoot ? _paths.Root : null;
}