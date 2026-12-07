using Microsoft.Extensions.DependencyInjection;

using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Services;
using QMM.App.Operations.ViewModels;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers the operation guard's UI half (F07): the guard with its error dialog, the ⚠ markers and the setup status
/// monitor.
/// </summary>
public static class OperationGuardServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IOperationGuard" />, <see cref="ISetupStatusMonitor" /> and the shared
    /// <see cref="OperationMarkersViewModel" />. Needs <c>AddQmmOperations</c>, <c>AddQmmDialogs</c>,
    /// <c>AddQmmAppShell</c> and the Settings window's opener (<c>AddQmmSettingsUi</c>).
    /// </summary>
    public static IServiceCollection AddQmmOperationGuard(this IServiceCollection services)
    {
        services.AddTransient<IOperationGuard, OperationGuard>();
        // Singletons: shared state (the markers) and a settings-change subscription (disposable).
        services.AddSingleton<OperationMarkersViewModel>();
        services.AddSingleton<IOperationMarkerUpdates>(provider => provider.GetRequiredService<OperationMarkersViewModel>());
        services.AddSingleton<ISetupStatusMonitor, SetupStatusMonitor>();
        return services;
    }
}