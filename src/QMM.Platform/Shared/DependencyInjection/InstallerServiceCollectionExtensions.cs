using Microsoft.Extensions.DependencyInjection;

using QMM.Core.Installer.Abstractions;
using QMM.Core.Installer.Services;
using QMM.Platform.Linux.Installer.Services;
using QMM.Platform.Windows.Installer.Services;

namespace QMM.Platform.Shared.DependencyInjection;

/// <summary>
/// Registers what keeps the installer's entry in the system's list of installed apps current (ADR 0014), choosing the
/// implementations for the running OS. Needs an <c>ApplicationFolder</c> and an <c>IVersionProvider</c>.
/// </summary>
public static class InstallerServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IInstallerEntryVersionSync" /> for the running OS. All are transient: they hold no state and
    /// nothing to dispose.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows or Linux.</exception>
    public static IServiceCollection AddQmmPlatformInstaller(this IServiceCollection services)
    {
        if (OperatingSystem.IsWindows())
        {
            services.AddTransient<ICurrentUserRegistry, WindowsCurrentUserRegistry>();
            services.AddTransient<IInstalledCopy, InstalledCopy>();
            services.AddTransient<IInstallerEntryVersionSync, InstallerEntryVersionSync>();
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddTransient<IInstallerEntryVersionSync, LinuxInstallerEntryVersionSync>();
        }
        else
        {
            throw new PlatformNotSupportedException("QMM runs on Windows and Linux.");
        }

        return services;
    }
}