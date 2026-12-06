using Microsoft.Extensions.DependencyInjection;

using QMM.Core.LoadFailures.Abstractions;
using QMM.Core.LoadFailures.Services;
using QMM.Core.LoadOrder.Abstractions;
using QMM.Core.LoadOrder.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers enable/disable, load order, auto-sort, clean-up and the <c>Player.log</c> load failures (F15). Needs the
/// modprefs store, <c>AddQmmSettings()</c> and an <c>IFileSystem</c>.
/// </summary>
public static class LoadOrderServiceCollectionExtensions
{
    /// <summary>
    /// Adds the load-order services and the <c>Player.log</c> reader.
    /// </summary>
    public static IServiceCollection AddQmmLoadOrder(this IServiceCollection services)
    {
        services.AddTransient<ILoadOrderEditor, LoadOrderEditor>();
        services.AddTransient<ILoadOrderSorter, LoadOrderSorter>();
        services.AddTransient<ILoadOrderService, LoadOrderService>();
        services.AddTransient<ILoadOrderStaging, LoadOrderStaging>();
        services.AddTransient<IPlayerLogParser, PlayerLogParser>();
        services.AddTransient<IPlayerLogReader, PlayerLogReader>();
        return services;
    }
}