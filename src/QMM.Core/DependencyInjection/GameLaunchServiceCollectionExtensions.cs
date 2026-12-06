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
    /// Adds <see cref="IGameLauncher" /> and <see cref="ILaunchCommandParser" />. Needs the settings, the process runner
    /// and a platform <see cref="IDefaultLaunchCommandProvider" /> (<c>AddQmmPlatformGameLaunch</c>).
    /// </summary>
    public static IServiceCollection AddQmmGameLaunch(this IServiceCollection services)
    {
        services.AddSingleton(GameLaunchOptions.Default);
        services.AddTransient<ILaunchCommandParser, LaunchCommandParser>();
        services.AddTransient<IGameLauncher, GameLauncher>();
        return services;
    }
}