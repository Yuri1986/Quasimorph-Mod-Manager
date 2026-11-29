using Microsoft.Extensions.DependencyInjection;

using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Services;
using QMM.App.Operations.ViewModels;
using QMM.App.Settings.Abstractions;
using QMM.App.Settings.Services;

namespace QMM.App;

/// <summary>
/// Registers the operation guard's UI half (F07): the guard with its error dialog, the ⚠ markers, the setup status
/// monitor and the placeholder "Open settings".
/// </summary>
public static class OperationGuardServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IOperationGuard" />, <see cref="ISetupStatusMonitor" />, the shared
    /// <see cref="OperationMarkersViewModel" /> and <see cref="ISettingsWindowOpener" />. Needs <c>AddQmmOperations</c>,
    /// <c>AddQmmDialogs</c> and <c>AddQmmAppShell</c>.
    /// </summary>
    public static IServiceCollection AddQmmOperationGuard(this IServiceCollection services)
    {
        services.AddTransient<IOperationGuard, OperationGuard>();
        // Replaced by the Settings window in F08.
        services.AddTransient<ISettingsWindowOpener, PlaceholderSettingsWindowOpener>();
        // Singletons: shared state (the markers) and a settings-change subscription (disposable).
        services.AddSingleton<OperationMarkersViewModel>();
        services.AddSingleton<ISetupStatusMonitor, SetupStatusMonitor>();
        return services;
    }
}