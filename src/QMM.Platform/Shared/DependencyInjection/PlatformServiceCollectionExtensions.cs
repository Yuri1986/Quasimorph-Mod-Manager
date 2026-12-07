using System.IO.Abstractions;

using Microsoft.Extensions.DependencyInjection;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Host.Abstractions;
using QMM.Core.Processes.Abstractions;
using QMM.Platform.Linux.AppData.Services;
using QMM.Platform.Linux.Host.Services;
using QMM.Platform.Shared.Host.Services;
using QMM.Platform.Shared.Processes.Services;
using QMM.Platform.Windows.AppData.Services;

namespace QMM.Platform.Shared.DependencyInjection;

/// <summary>
/// Registers QMM.Platform's infrastructure services (F01), choosing the implementations for the running OS.
/// </summary>
public static class PlatformServiceCollectionExtensions
{
    /// <summary>
    /// Adds the real file system, environment, process runner and starter, the OS's default app-data location, and on
    /// Linux the XDG base directories and the running AppImage. All are transient: they hold no state and nothing to
    /// dispose.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows or Linux.</exception>
    public static IServiceCollection AddQmmPlatform(this IServiceCollection services)
    {
        services.AddTransient<IFileSystem, FileSystem>();
        services.AddTransient<ISystemEnvironment, SystemEnvironment>();
        services.AddTransient<IProcessRunner, SystemProcessRunner>();
        services.AddTransient<IProcessStarter, SystemProcessStarter>();

        if (OperatingSystem.IsWindows())
        {
            services.AddTransient<IAppDataLocation, WindowsAppDataLocation>();
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddTransient<IXdgDirectories, XdgDirectories>();
            services.AddTransient<IRunningAppImage, RunningAppImage>();
            services.AddTransient<IAppDataLocation, LinuxAppDataLocation>();
        }
        else
        {
            throw new PlatformNotSupportedException("QMM runs on Windows and Linux.");
        }

        return services;
    }
}