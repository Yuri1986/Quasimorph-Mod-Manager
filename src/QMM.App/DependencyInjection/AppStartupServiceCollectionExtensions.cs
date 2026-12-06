using Microsoft.Extensions.DependencyInjection;

using QMM.App.Startup.Abstractions;
using QMM.App.Startup.Services;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers what runs once the main window is open: <see cref="IStartupCoordinator" /> and its steps.
/// </summary>
public static class AppStartupServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IStartupCoordinator" /> and its <see cref="IStartupStep" />s, in the order they run. Needs
    /// <c>AddQmmAppShell</c>, <c>AddQmmAppInstallation</c>, <c>AddQmmLibraryView</c>, <c>AddQmmAppModLists</c>,
    /// <c>AddQmmAppQueue</c> and <c>AddQmmAppModUpdates</c>.
    /// </summary>
    public static IServiceCollection AddQmmAppStartup(this IServiceCollection services)
    {
        services.AddTransient<IStartupCoordinator, StartupCoordinator>();

        // The order of these lines is the order the steps run in. The clean-up and the library scan both work in the
        // mods folder, and the startup sequence's mod update check reads it again, so they run one after another.
        services.AddTransient<IStartupStep, InstallCleanupStartupStep>();
        services.AddTransient<IStartupStep, LibraryStartupStep>();
        services.AddTransient<IStartupStep, ModListsStartupStep>();
        services.AddTransient<IStartupStep, DownloadQueueStartupStep>();
        services.AddTransient<IStartupStep, StartupSequenceStep>();
        return services;
    }
}