using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers mod updates (F18): the version rules, the update check, the remembered check results and the updater.
/// Needs <c>AddQmmWorkshopApi()</c>, <c>AddQmmQueue()</c> and <c>AddQmmGitHub()</c>, and an <c>IGitHubRateLimitPrompt</c>
/// (the app registers the dialog).
/// </summary>
public static class ModUpdatesServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IModVersionComparer" />, <see cref="IModUpdateChecker" /> with one
    /// <see cref="IModSourceUpdateChecker" /> per updatable source kind, <see cref="IModUpdateStatusCache" /> and
    /// <see cref="IModUpdater" /> with one <see cref="IModSourceUpdater" /> per updatable source kind.
    /// </summary>
    public static IServiceCollection AddQmmModUpdates(this IServiceCollection services)
    {
        services.AddTransient<IModVersionComparer, ModVersionComparer>();
        // One checker per updatable source kind, asked in this order.
        services.TryAddEnumerable(ServiceDescriptor.Transient<IModSourceUpdateChecker, WorkshopUpdateChecker>());
        services.TryAddEnumerable(ServiceDescriptor.Transient<IModSourceUpdateChecker, GitHubUpdateChecker>());
        services.AddTransient<IModUpdateChecker, ModUpdateChecker>();
        // One updater per updatable source kind, asked in this order.
        services.TryAddEnumerable(ServiceDescriptor.Transient<IModSourceUpdater, WorkshopModUpdater>());
        services.TryAddEnumerable(ServiceDescriptor.Transient<IModSourceUpdater, GitHubModUpdater>());
        services.AddTransient<IModUpdater, ModUpdater>();
        // Singleton: shared state (the newest versions the last check found).
        services.AddSingleton<IModUpdateStatusCache, ModUpdateStatusCache>();
        return services;
    }
}