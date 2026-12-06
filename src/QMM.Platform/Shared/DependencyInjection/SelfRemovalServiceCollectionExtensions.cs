using Microsoft.Extensions.DependencyInjection;

using QMM.Core.SelfRemoval.Abstractions;
using QMM.Platform.Linux.SelfRemoval.Services;
using QMM.Platform.Windows.SelfRemoval.Services;

namespace QMM.Platform.Shared.DependencyInjection;

/// <summary>
/// Registers "Remove QMM from this computer" for the running OS (ADR 0014). Needs the installer and desktop
/// integration registrations.
/// </summary>
public static class SelfRemovalServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IQmmRemoval" />.
    /// </summary>
    public static IServiceCollection AddQmmPlatformSelfRemoval(this IServiceCollection services)
    {
        if (OperatingSystem.IsWindows())
        {
            services.AddTransient<IQmmRemoval, WindowsQmmRemoval>();
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddTransient<IQmmRemoval, LinuxQmmRemoval>();
        }
        else
        {
            throw new PlatformNotSupportedException("QMM runs on Windows and Linux.");
        }

        return services;
    }
}