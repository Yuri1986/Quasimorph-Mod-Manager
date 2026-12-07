using Microsoft.Extensions.DependencyInjection;

using QMM.Core.LoadOrder.Abstractions;
using QMM.Core.LoadOrder.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers enable/disable, load order, auto-sort and clean-up (F15). Needs <c>AddQmmModPrefs()</c>,
/// <c>AddQmmSettings()</c> and an <c>IFileSystem</c>.
/// </summary>
public static class LoadOrderServiceCollectionExtensions
{
    /// <summary>
    /// Adds the load-order services.
    /// </summary>
    public static IServiceCollection AddQmmLoadOrder(this IServiceCollection services)
    {
        services.AddTransient<ILoadOrderEditor, LoadOrderEditor>();
        services.AddTransient<ILoadOrderSorter, LoadOrderSorter>();
        services.AddTransient<ILoadOrderService, LoadOrderService>();
        services.AddTransient<ILoadOrderStaging, LoadOrderStaging>();
        return services;
    }
}