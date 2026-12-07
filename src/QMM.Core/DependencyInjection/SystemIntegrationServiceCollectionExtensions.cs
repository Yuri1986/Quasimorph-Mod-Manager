using Microsoft.Extensions.DependencyInjection;

using QMM.Core.GameProcess.Abstractions;
using QMM.Core.GameProcess.Services;
using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Services;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Models;
using QMM.Core.Shell.Services;
using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the OS-independent half of the trash, game-process detection and shell open (F05). The per-OS half comes
/// from QMM.Platform's <c>AddQmmPlatformSystemIntegration()</c>.
/// </summary>
public static class SystemIntegrationServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="ITrash" /> with the <c>&lt;AppData&gt;/trash</c> fallback, the game-process matcher and
    /// <see cref="IShellLauncher" /> with the <see cref="IEarlyExitWatcher" /> it shares with the game launcher.
    /// </summary>
    public static IServiceCollection AddQmmSystemIntegration(this IServiceCollection services)
    {
        services.AddTransient<ITrash, TrashWithFallback>();
        services.AddTransient<ITrashFallback, AppDataTrashFallback>();
        services.AddTransient<IGameProcessMatcher, GameProcessMatcher>();
        services.AddSingleton(ShellLauncherOptions.Default);
        services.AddTransient<IShellLauncher, ShellLauncher>();
        // Shared by both launchers (the shell launcher here and the game launcher in AddQmmGameLaunch).
        services.AddTransient<IEarlyExitWatcher, EarlyExitWatcher>();
        return services;
    }
}