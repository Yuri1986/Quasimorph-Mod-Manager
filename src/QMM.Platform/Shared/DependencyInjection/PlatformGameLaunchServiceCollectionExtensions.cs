using Microsoft.Extensions.DependencyInjection;

using QMM.Core.GameLaunch.Models;

namespace QMM.Platform.Shared.DependencyInjection;

/// <summary>
/// Registers this OS's default way to start the game (F08).
/// </summary>
public static class PlatformGameLaunchServiceCollectionExtensions
{
    /// <summary>
    /// Adds the <see cref="GameExecutable" /> of the current OS: <c>Quasimorph.exe</c> on Windows, the native
    /// <c>Quasimorph.x86_64</c> on Linux (a Windows build there needs Wine or a launcher, so the Launch command setting).
    /// A singleton instance: a constant value.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows or Linux.</exception>
    public static IServiceCollection AddQmmPlatformGameLaunch(this IServiceCollection services)
    {
        if (OperatingSystem.IsWindows())
        {
            services.AddSingleton(new GameExecutable("Quasimorph.exe"));
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddSingleton(new GameExecutable("Quasimorph.x86_64"));
        }
        else
        {
            throw new PlatformNotSupportedException("QMM runs on Windows and Linux.");
        }

        return services;
    }
}