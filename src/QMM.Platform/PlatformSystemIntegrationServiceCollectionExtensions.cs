using Microsoft.Extensions.DependencyInjection;

using QMM.Core.GameProcess.Abstractions;
using QMM.Core.Processes.Abstractions;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Trash.Abstractions;
using QMM.Platform.Linux.GameProcess.Services;
using QMM.Platform.Linux.Shell.Services;
using QMM.Platform.Linux.Trash.Services;
using QMM.Platform.MacOS.GameProcess.Services;
using QMM.Platform.MacOS.Shell.Services;
using QMM.Platform.MacOS.Trash.Services;
using QMM.Platform.Shared.Processes.Services;
using QMM.Platform.Windows.GameProcess.Services;
using QMM.Platform.Windows.Shell.Services;
using QMM.Platform.Windows.Trash.Services;

namespace QMM.Platform;

/// <summary>
/// Registers the per-OS half of the trash, game-process detection and shell open (F05). The OS-independent half comes
/// from QMM.Core's <c>AddQmmSystemIntegration()</c>.
/// </summary>
public static class PlatformSystemIntegrationServiceCollectionExtensions
{
    /// <summary>
    /// Adds the running OS's system trashes (in the order they are tried), game-process detector and shell opener.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows, Linux or macOS.</exception>
    public static IServiceCollection AddQmmPlatformSystemIntegration(this IServiceCollection services)
    {
        services.AddTransient<IRunningProcessList, SystemRunningProcessList>();

        if (OperatingSystem.IsWindows())
        {
            services.AddTransient<ISystemTrash, WindowsRecycleBin>();
            services.AddTransient<IGameProcessDetector, WindowsGameProcessDetector>();
            services.AddTransient<IShellOpenCommandFactory, WindowsShellOpenCommandFactory>();
        }
        else if (OperatingSystem.IsMacOS())
        {
            services.AddTransient<ISystemTrash, FinderTrash>();
            services.AddTransient<ISystemTrash, MacOSHomeTrash>();
            services.AddTransient<IGameProcessDetector, MacOSGameProcessDetector>();
            services.AddTransient<IShellOpenCommandFactory, MacOSShellOpenCommandFactory>();
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddTransient<ISystemTrash, GioTrash>();
            services.AddTransient<ISystemTrash, FreedesktopHomeTrash>();
            services.AddTransient<IGameProcessDetector, LinuxGameProcessDetector>();
            services.AddTransient<IShellOpenCommandFactory, LinuxShellOpenCommandFactory>();
        }
        else
        {
            throw new PlatformNotSupportedException("QMM runs on Windows, Linux and macOS.");
        }

        return services;
    }
}