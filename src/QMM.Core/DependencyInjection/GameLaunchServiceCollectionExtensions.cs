using Microsoft.Extensions.DependencyInjection;

using QMM.Core.GameLaunch.Abstractions;
using QMM.Core.GameLaunch.Models;
using QMM.Core.GameLaunch.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the game launcher (F08).
/// </summary>
public static class GameLaunchServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IGameLauncher" />, <see cref="ILaunchCommandParser" /> and <see cref="IDefaultLaunchCommandProvider" />.
    /// Needs the settings, the process starter, <c>AddQmmSystemIntegration()</c> (the early-exit watcher) and the
    /// platform's <see cref="GameExecutable" /> (<c>AddQmmPlatformGameLaunch</c>).
    /// </summary>
    public static IServiceCollection AddQmmGameLaunch(this IServiceCollection services)
    {
        services.AddSingleton(GameLaunchOptions.Default);
        services.AddTransient<ILaunchCommandParser, LaunchCommandParser>();
        services.AddTransient<IDefaultLaunchCommandProvider, DefaultLaunchCommandProvider>();
        services.AddTransient<IGameLauncher, GameLauncher>();
        return services;
    }
}