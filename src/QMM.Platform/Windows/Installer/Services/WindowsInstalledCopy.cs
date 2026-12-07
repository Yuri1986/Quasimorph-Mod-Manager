using QMM.Core.Installer.Abstractions;
using QMM.Core.Installer.Models;
using QMM.Platform.Windows.Installer.Models;

namespace QMM.Platform.Windows.Installer.Services;

/// <summary>
/// <see cref="IInstalledCopy" /> over the per-user uninstall entry of QMM's Windows installer
/// (<see cref="WindowsUninstallEntry.Key" />).
/// </summary>
public sealed class WindowsInstalledCopy : IInstalledCopy
{
    private readonly ICurrentUserRegistry _registry;
    private readonly ApplicationFolder _applicationFolder;

    public WindowsInstalledCopy(ICurrentUserRegistry registry, ApplicationFolder applicationFolder)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(applicationFolder);
        _registry = registry;
        _applicationFolder = applicationFolder;
    }

    /// <inheritdoc />
    public InstalledCopyInfo? Find()
    {
        var installLocation = _registry.GetString(WindowsUninstallEntry.Key, "InstallLocation");
        if (string.IsNullOrWhiteSpace(installLocation) || !IsRunningFrom(installLocation))
        {
            return null;
        }

        var uninstaller = _registry.GetString(WindowsUninstallEntry.Key, "UninstallString")?.Trim().Trim('"');
        return new InstalledCopyInfo(installLocation, string.IsNullOrWhiteSpace(uninstaller) ? null : uninstaller);
    }

    // The executable runs from <install folder>\current, so its parent is the folder the installer recorded.
    // Windows paths compare case-insensitively; this entry only exists on Windows.
    private bool IsRunningFrom(string installLocation)
    {
        var executableFolder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(_applicationFolder.Path));
        var installRoot = Path.GetDirectoryName(executableFolder);
        return installRoot is not null && string.Equals(
            installRoot,
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(installLocation)),
            StringComparison.OrdinalIgnoreCase);
    }
}