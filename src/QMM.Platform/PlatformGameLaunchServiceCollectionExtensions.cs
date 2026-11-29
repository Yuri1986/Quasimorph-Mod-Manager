using Microsoft.Extensions.DependencyInjection;

using QMM.Core.GameLaunch.Abstractions;
using QMM.Platform.Linux.GameLaunch.Services;
using QMM.Platform.MacOS.GameLaunch.Services;
using QMM.Platform.Windows.GameLaunch.Services;

namespace QMM.Platform;

/// <summary>
/// Registers this OS's default way to start the game (F08).
/// </summary>
public static class PlatformGameLaunchServiceCollectionExtensions
{
    /// <summary>
    /// Adds the <see cref="IDefaultLaunchCommandProvider" /> for the current OS.
    /// </summary>
    public static IServiceCollection AddQmmPlatformGameLaunch(this IServiceCollection services)
    {
        if (OperatingSystem.IsWindows())
        {
            services.AddTransient<IDefaultLaunchCommandProvider, WindowsDefaultLaunchCommandProvider>();
        }
        else if (OperatingSystem.IsMacOS())
        {
            services.AddTransient<IDefaultLaunchCommandProvider, MacOSDefaultLaunchCommandProvider>();
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddTransient<IDefaultLaunchCommandProvider, LinuxDefaultLaunchCommandProvider>();
        }
        else
        {
            throw new PlatformNotSupportedException("QMM runs on Windows, Linux and macOS.");
        }

        return services;
    }
}