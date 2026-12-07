using Microsoft.Extensions.DependencyInjection;

using QMM.Core.GameProcess.Abstractions;
using QMM.Core.Processes.Abstractions;
using QMM.Core.Shell.Models;
using QMM.Core.Trash.Abstractions;
using QMM.Platform.Linux.GameProcess.Services;
using QMM.Platform.Linux.Trash.Services;
using QMM.Platform.Shared.Processes.Services;
using QMM.Platform.Windows.GameProcess.Services;
using QMM.Platform.Windows.Trash.Services;

namespace QMM.Platform.Shared.DependencyInjection;

/// <summary>
/// Registers the per-OS half of the trash, game-process detection and shell open (F05). The OS-independent half comes
/// from QMM.Core's <c>AddQmmSystemIntegration()</c>.
/// </summary>
public static class PlatformSystemIntegrationServiceCollectionExtensions
{
    /// <summary>
    /// Adds the running OS's system trashes (in the order they are tried), game-process detector and
    /// <see cref="ShellOpener" />: <c>explorer</c> on Windows, which returns exit code 1 even after opening a window (so
    /// its exit code is ignored), and <c>xdg-open</c> on Linux. The opener is a singleton instance (constant values);
    /// the rest is transient.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows or Linux.</exception>
    public static IServiceCollection AddQmmPlatformSystemIntegration(this IServiceCollection services)
    {
        services.AddTransient<IRunningProcessList, SystemRunningProcessList>();
        services.AddPerOs<IGameProcessDetector>(
            typeof(WindowsGameProcessDetector),
            typeof(LinuxGameProcessDetector),
            ServiceLifetime.Transient);

        if (OperatingSystem.IsWindows())
        {
            services.AddTransient<ISystemTrash, WindowsRecycleBin>();
            services.AddSingleton(new ShellOpener("explorer", ExitCodeIsReliable: false));
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddTransient<ISystemTrash, GioTrash>();
            services.AddTransient<ISystemTrash, FreedesktopHomeTrash>();
            services.AddSingleton(new ShellOpener("xdg-open", ExitCodeIsReliable: true));
        }
        else
        {
            throw new PlatformNotSupportedException("QMM runs on Windows and Linux.");
        }

        return services;
    }
}