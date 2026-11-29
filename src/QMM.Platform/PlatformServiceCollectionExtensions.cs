using System.IO.Abstractions;

using Microsoft.Extensions.DependencyInjection;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Host.Abstractions;
using QMM.Core.Processes.Abstractions;
using QMM.Platform.Linux.AppData.Services;
using QMM.Platform.MacOS.AppData.Services;
using QMM.Platform.Shared.Host.Services;
using QMM.Platform.Shared.Processes.Services;
using QMM.Platform.Windows.AppData.Services;

namespace QMM.Platform;

/// <summary>
/// Registers QMM.Platform's infrastructure services (F01), choosing the implementations for the running OS.
/// </summary>
public static class PlatformServiceCollectionExtensions
{
    /// <summary>
    /// Adds the real file system, environment, process runner and the OS's default app-data location.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows, Linux or macOS.</exception>
    public static IServiceCollection AddQmmPlatform(this IServiceCollection services)
    {
        services.AddTransient<IFileSystem, FileSystem>();
        services.AddTransient<ISystemEnvironment, SystemEnvironment>();
        services.AddTransient<IProcessRunner, SystemProcessRunner>();

        if (OperatingSystem.IsWindows())
        {
            services.AddTransient<IAppDataLocation, WindowsAppDataLocation>();
        }
        else if (OperatingSystem.IsMacOS())
        {
            services.AddTransient<IAppDataLocation, MacOSAppDataLocation>();
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddTransient<IAppDataLocation, LinuxAppDataLocation>();
        }
        else
        {
            throw new PlatformNotSupportedException("QMM runs on Windows, Linux and macOS.");
        }

        return services;
    }
}