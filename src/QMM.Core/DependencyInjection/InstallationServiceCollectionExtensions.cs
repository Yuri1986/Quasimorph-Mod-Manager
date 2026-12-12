using Microsoft.Extensions.DependencyInjection;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Services;
using QMM.Core.Removal.Abstractions;
using QMM.Core.Removal.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the install pipeline and Remove (F10). Needs <c>AddQmmCore()</c>, <c>AddQmmAppData()</c>,
/// <c>AddQmmSettings()</c>, <c>AddQmmModPrefs()</c>, <c>AddQmmSystemIntegration()</c> (the trash),
/// <c>AddQmmLibrary()</c>, an <c>IFileSystem</c>, and an <see cref="IDuplicateResolver" /> from the app.
/// </summary>
public static class InstallationServiceCollectionExtensions
{
    /// <summary>
    /// Adds the installer, its steps, the leftover cleaner and the remover.
    /// </summary>
    public static IServiceCollection AddQmmInstallation(this IServiceCollection services)
    {
        services.AddTransient<IModRootLocator, ModRootLocator>();
        services.AddTransient<ITargetFolderSelector, TargetFolderSelector>();
        services.AddTransient<IModFolderSwapper, ModFolderSwapper>();
        services.AddTransient<IInstallLeftoverCleaner, InstallLeftoverCleaner>();
        services.AddTransient<IInstallBookkeeper, InstallBookkeeper>();
        services.AddTransient<IModDependencyChecker, ModDependencyChecker>();
        services.AddTransient<IInstallPlanner, InstallPlanner>();
        services.AddTransient<IModInstaller, ModInstaller>();
        services.AddTransient<IModRemover, ModRemover>();
        return services;
    }
}