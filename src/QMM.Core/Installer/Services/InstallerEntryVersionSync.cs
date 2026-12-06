using System.Security;

using Microsoft.Extensions.Logging;

using QMM.Core.Installer.Abstractions;
using QMM.Core.Versioning.Abstractions;

namespace QMM.Core.Installer.Services;

/// <summary>
/// <see cref="IInstallerEntryVersionSync" /> for the uninstall entry that QMM's Inno Setup installer writes under
/// <c>HKCU</c> (ADR 0014). Velopack applies updates to that install, but skips the entry because the install has
/// Velopack's portable layout, so <c>DisplayVersion</c> is rewritten here at startup.
/// </summary>
public sealed class InstallerEntryVersionSync(
    IInstalledCopy installedCopy,
    ICurrentUserRegistry registry,
    IVersionProvider version,
    ILogger<InstallerEntryVersionSync> logger) : IInstallerEntryVersionSync
{
    /// <inheritdoc />
    public void Sync()
    {
        if (installedCopy.Find() is null)
        {
            return;
        }

        var current = version.InformationalVersion;
        if (registry.GetString(InstalledCopy.UninstallKey, "DisplayVersion") == current)
        {
            return;
        }

        try
        {
            registry.SetString(InstalledCopy.UninstallKey, "DisplayVersion", current);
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
}