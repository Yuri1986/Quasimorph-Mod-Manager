using Microsoft.Extensions.DependencyInjection;

using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the Steam Community addresses and the Workshop install source (F13). Needs <c>AddQmmCore()</c>,
/// <c>AddQmmSettings()</c>, <c>AddQmmLibrary()</c>, <c>AddQmmInstallation()</c>, <c>AddQmmSteamCmd()</c>,
/// <c>AddQmmWorkshopApi()</c> and an <c>IFileSystem</c>.
/// </summary>
public static class WorkshopServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IWorkshopUrls" />, <see cref="IWorkshopAddresses" />, <see cref="IWorkshopModSourceFactory" />,
    /// <see cref="IWorkshopInstallPlanner" /> and <see cref="IWorkshopItemsInstaller" />.
    /// </summary>
    public static IServiceCollection AddQmmWorkshop(this IServiceCollection services)
    {
        services.AddTransient<IWorkshopUrls, WorkshopUrls>();
        services.AddTransient<IWorkshopAddresses, WorkshopAddresses>();
        services.AddTransient<IWorkshopModSourceFactory, WorkshopModSourceFactory>();
        services.AddTransient<IWorkshopInstallPlanner, WorkshopInstallPlanner>();
        services.AddTransient<IWorkshopItemsInstaller, WorkshopItemsInstaller>();
        return services;
    }
}