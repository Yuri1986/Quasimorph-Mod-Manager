using QMM.Core.Installer.Abstractions;
using QMM.Core.Installer.Models;

namespace QMM.Core.Installer.Services;

/// <summary>
/// <see cref="IInstalledCopy" /> over the per-user uninstall entry of QMM's Windows installer.
/// </summary>
public sealed class InstalledCopy(ICurrentUserRegistry registry, ApplicationFolder applicationFolder) : IInstalledCopy
{
    /// <summary>
    /// The installer's uninstall entry below <c>HKEY_CURRENT_USER</c> (Inno Setup appends <c>_is1</c> to the AppId).
    /// </summary>
    public const string UninstallKey =
        @"Software\Microsoft\Windows\CurrentVersion\Uninstall\{6F0B2D4E-3C1A-4E8B-9D57-2A41C8E0B913}_is1";

    /// <inheritdoc />
    public InstalledCopyInfo? Find()
    {
        var installLocation = registry.GetString(UninstallKey, "InstallLocation");
        if (string.IsNullOrWhiteSpace(installLocation) || !IsRunningFrom(installLocation))
        {
            return null;
        }

        var uninstaller = registry.GetString(UninstallKey, "UninstallString")?.Trim().Trim('"');
        return new InstalledCopyInfo(installLocation, string.IsNullOrWhiteSpace(uninstaller) ? null : uninstaller);
    }

    // The executable runs from <install folder>\current, so its parent is the folder the installer recorded.
    // Windows paths compare case-insensitively; this entry only exists on Windows.
    private bool IsRunningFrom(string installLocation)
    {
        var executableFolder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(applicationFolder.Path));
        var installRoot = Path.GetDirectoryName(executableFolder);
        return installRoot is not null && string.Equals(
            installRoot,
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(installLocation)),
            StringComparison.OrdinalIgnoreCase);
    }
}