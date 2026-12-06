using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using QMM.Core.GameLaunch.Abstractions;
using QMM.Core.GameLaunch.Models;
using QMM.Core.GameLaunch.Services;
using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the game launcher (F08).
/// </summary>
public static class GameLaunchServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IGameLauncher" /> and <see cref="ILaunchCommandParser" />. Needs the settings, the process starter
    /// and a platform <see cref="IDefaultLaunchCommandProvider" /> (<c>AddQmmPlatformGameLaunch</c>).
    /// </summary>
    public static IServiceCollection AddQmmGameLaunch(this IServiceCollection services)
    {
        services.AddSingleton(GameLaunchOptions.Default);
        services.AddTransient<ILaunchCommandParser, LaunchCommandParser>();
        services.AddTransient<IGameLauncher, GameLauncher>();
        // Shared with the other launcher; TryAdd keeps a single registration when both are added.
        services.TryAddTransient<IEarlyExitWatcher, EarlyExitWatcher>();
        return services;
    }
}