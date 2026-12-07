using Microsoft.Extensions.DependencyInjection;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;
using QMM.Platform.Linux.SteamCmd.Services;
using QMM.Platform.Windows.SteamCmd.Services;

namespace QMM.Platform.Shared.DependencyInjection;

/// <summary>
/// Registers the OS's SteamCMD details (F02) and how files are made executable (F11).
/// </summary>
public static class PlatformSteamCmdServiceCollectionExtensions
{
    /// <summary>
    /// Adds the <see cref="SteamCmdPlatform" /> (a singleton instance: constant values) and the transient
    /// <see cref="IExecutableFileMarker" /> of the running OS.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows or Linux.</exception>
    public static IServiceCollection AddQmmSteamCmdPlatform(this IServiceCollection services)
    {
        services.AddPerOs<IExecutableFileMarker>(
            typeof(WindowsExecutableFileMarker),
            typeof(LinuxExecutableFileMarker),
            ServiceLifetime.Transient);

        if (OperatingSystem.IsWindows())
        {
            services.AddSingleton(new SteamCmdPlatform(
                "steamcmd.exe",
                new Uri("https://steamcdn-a.akamaihd.net/client/installer/steamcmd.zip"),
                MissingLibraryHint: null));
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddSingleton(new SteamCmdPlatform(
                "steamcmd.sh",
                new Uri("https://steamcdn-a.akamaihd.net/client/installer/steamcmd_linux.tar.gz"),
                "SteamCMD needs 32-bit libraries. Install lib32gcc-s1 on Debian or Ubuntu, or glibc.i686 and libstdc++.i686 on Fedora, then try again."));
        }
        else
        {
            throw new PlatformNotSupportedException("QMM runs on Windows and Linux.");
        }

        return services;
    }
}