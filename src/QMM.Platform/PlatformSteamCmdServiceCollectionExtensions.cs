using Microsoft.Extensions.DependencyInjection;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Platform.Linux.SteamCmd.Services;
using QMM.Platform.MacOS.SteamCmd.Services;
using QMM.Platform.Shared.SteamCmd.Services;
using QMM.Platform.Windows.SteamCmd.Services;

namespace QMM.Platform;

/// <summary>
/// Registers the OS's SteamCMD details (F02) and how files are made executable (F11).
/// </summary>
public static class PlatformSteamCmdServiceCollectionExtensions
{
    /// <summary>
    /// Adds the <see cref="ISteamCmdPlatform" /> and <see cref="IExecutableFileMarker" /> of the running OS.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows, Linux or macOS.</exception>
    public static IServiceCollection AddQmmSteamCmdPlatform(this IServiceCollection services)
    {
        if (OperatingSystem.IsWindows())
        {
            services.AddTransient<ISteamCmdPlatform, WindowsSteamCmdPlatform>();
            services.AddTransient<IExecutableFileMarker, WindowsExecutableFileMarker>();
        }
        else if (OperatingSystem.IsMacOS())
        {
            services.AddTransient<ISteamCmdPlatform, MacOSSteamCmdPlatform>();
            services.AddTransient<IExecutableFileMarker, UnixExecutableFileMarker>();
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddTransient<ISteamCmdPlatform, LinuxSteamCmdPlatform>();
            services.AddTransient<IExecutableFileMarker, UnixExecutableFileMarker>();
        }
        else
        {
            throw new PlatformNotSupportedException("QMM runs on Windows, Linux and macOS.");
        }

        return services;
    }
}