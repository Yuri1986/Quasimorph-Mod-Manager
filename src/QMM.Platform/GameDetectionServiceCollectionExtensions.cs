using Microsoft.Extensions.DependencyInjection;

using QMM.Core.GameDetection.Abstractions;
using QMM.Platform.Linux.GameDetection.Services;
using QMM.Platform.MacOS.GameDetection.Services;
using QMM.Platform.Shared.GameDetection.Services;
using QMM.Platform.Windows.GameDetection.Services;

namespace QMM.Platform;

/// <summary>
/// Registers game and game-data folder detection (F04), choosing the implementations for the running OS.
/// </summary>
public static class GameDetectionServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IGameLocator" /> and <see cref="IGameDataLocator" /> for the running OS, with what they need.
    /// All are transient: they hold no state and nothing to dispose.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows, Linux or macOS.</exception>
    public static IServiceCollection AddQmmGameDetection(this IServiceCollection services)
    {
        if (OperatingSystem.IsWindows())
        {
            services.AddTransient<IRegistryReader, WindowsRegistryReader>();
            services.AddTransient<IDriveEnumerator, FixedDriveEnumerator>();
            services.AddTransient<IGameLocator, WindowsGameLocator>();
            services.AddTransient<IGameDataLocator, WindowsGameDataLocator>();
        }
        else if (OperatingSystem.IsMacOS())
        {
            services.AddTransient<IGameLocator, MacOSGameLocator>();
            services.AddTransient<IGameDataLocator, MacOSGameDataLocator>();
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddTransient<IHeroicGogLibrary, HeroicGogLibrary>();
            services.AddTransient<IGameLocator, LinuxGameLocator>();
            services.AddTransient<IGameDataLocator, LinuxGameDataLocator>();
        }
        else
        {
            throw new PlatformNotSupportedException("QMM runs on Windows, Linux and macOS.");
        }

        return services;
    }
}