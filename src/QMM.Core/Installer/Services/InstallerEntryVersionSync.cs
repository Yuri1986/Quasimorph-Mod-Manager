using System.Security;

using Microsoft.Extensions.Logging;

using QMM.Core.Installer.Abstractions;
using QMM.Core.Installer.Models;
using QMM.Core.Versioning.Abstractions;

namespace QMM.Core.Installer.Services;

/// <summary>
/// <see cref="IInstallerEntryVersionSync" /> for the uninstall entry that QMM's Inno Setup installer writes under
/// <c>HKCU</c> (ADR 0014). Velopack applies updates to that install, but skips the entry because the install has
/// Velopack's portable layout, so <c>DisplayVersion</c> is rewritten here at startup.
/// </summary>
public sealed class InstallerEntryVersionSync(
    ICurrentUserRegistry registry,
    ApplicationFolder applicationFolder,
    IVersionProvider version,
    ILogger<InstallerEntryVersionSync> logger) : IInstallerEntryVersionSync
{
    /// <summary>
    /// Inno Setup's uninstall key: the installer's AppId followed by <c>_is1</c>. Keep the AppId in step with
    /// <c>scripts/installer/windows/QMM.iss</c>.
    /// </summary>
    public const string UninstallKey =
        @"Software\Microsoft\Windows\CurrentVersion\Uninstall\{6F0B2D4E-3C1A-4E8B-9D57-2A41C8E0B913}_is1";

    /// <inheritdoc />
    public void Sync()
    {
        var installLocation = registry.GetString(UninstallKey, "InstallLocation");
        if (string.IsNullOrWhiteSpace(installLocation) || !IsRunningFrom(installLocation))
        {
            return;
        }

        var current = version.InformationalVersion;
        if (registry.GetString(UninstallKey, "DisplayVersion") == current)
        {
            return;
        }

        try
        {
            registry.SetString(UninstallKey, "DisplayVersion", current);
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Updated the version in Installed apps to {Version}", current);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            logger.LogWarning(exception, "Couldn't update the version in Installed apps to {Version}", current);
        }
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