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
public sealed class InstallerEntryVersionSync : IInstallerEntryVersionSync
{
    private readonly IInstalledCopy _installedCopy;
    private readonly ICurrentUserRegistry _registry;
    private readonly IVersionProvider _version;
    private readonly ILogger<InstallerEntryVersionSync> _logger;

    public InstallerEntryVersionSync(
        IInstalledCopy installedCopy,
        ICurrentUserRegistry registry,
        IVersionProvider version,
        ILogger<InstallerEntryVersionSync> logger)
    {
        ArgumentNullException.ThrowIfNull(installedCopy);
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(logger);
        _installedCopy = installedCopy;
        _registry = registry;
        _version = version;
        _logger = logger;
    }

    /// <inheritdoc />
    public void Sync()
    {
        // Finding the entry reads the registry too, so everything is inside the try: this runs at startup.
        var current = _version.InformationalVersion;
        try
        {
            if (_installedCopy.Find() is null
                || _registry.GetString(InstalledCopy.UninstallKey, "DisplayVersion") == current)
            {
                return;
            }

            _registry.SetString(InstalledCopy.UninstallKey, "DisplayVersion", current);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Updated the version in Installed apps to {Version}", current);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            _logger.LogWarning(exception, "Couldn't update the version in Installed apps to {Version}", current);
        }
    }
}