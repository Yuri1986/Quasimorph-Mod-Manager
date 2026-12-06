using Microsoft.Extensions.DependencyInjection;

using QMM.App.SelfUpdate.Abstractions;
using QMM.App.SelfUpdate.Services;
using QMM.App.SelfUpdate.ViewModels;
using QMM.App.SelfUpdate.Views;
using QMM.App.Startup.Abstractions;
using QMM.Core.SelfUpdate.Abstractions;
using QMM.Core.SelfUpdate.Services;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers QMM's self-update (F22): the Velopack adapter, the <see cref="ISelfUpdateService" /> chosen by install kind,
/// the prompt's view, the workflow behind startup step 2 and Help → Check for QMM updates, and the "Updated to" notice.
/// Needs <c>AddQmmSelfUpdate</c>, <c>AddQmmGitHub</c>, <c>AddQmmOperations</c>, <c>AddQmmDialogs</c> and
/// <c>AddQmmAppShell</c>.
/// </summary>
public static class AppSelfUpdateServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IVelopackUpdateSourceFactory" />, <see cref="IVelopackUpdateManager" />, <see cref="VelopackSelfUpdateService" />,
    /// <see cref="ISelfUpdateService" />, <see cref="ISelfUpdateWorkflow" />, <see cref="IStartupSelfUpdateCheck" /> and
    /// <see cref="IUpdatedToNotice" />.
    /// </summary>
    public static IServiceCollection AddQmmAppSelfUpdate(this IServiceCollection services)
    {
        // Singleton: values computed once (the update feed; whether Velopack installed this copy).
        services.AddSingleton<IVelopackUpdateSourceFactory, VelopackUpdateSourceFactory>();
        services.AddSingleton<IVelopackUpdateManager, VelopackUpdateManager>();
        services.AddTransient<VelopackSelfUpdateService>();
        // The install kind decides (spec "QMM self-update"): Velopack installs update in place, others are notify only.
        services.AddTransient<ISelfUpdateService>(provider => provider.GetRequiredService<IVelopackUpdateManager>().IsInstalled
            ? provider.GetRequiredService<VelopackSelfUpdateService>()
            : provider.GetRequiredService<NotifyOnlySelfUpdateService>());
        // Singleton: shared state (whether a check runs, the startup note it showed); one instance behind both interfaces.
        services.AddSingleton<SelfUpdateWorkflow>();
        services.AddSingleton<ISelfUpdateWorkflow>(provider => provider.GetRequiredService<SelfUpdateWorkflow>());
        services.AddSingleton<IStartupSelfUpdateCheck>(provider => provider.GetRequiredService<SelfUpdateWorkflow>());
        services.AddTransient<IUpdatedToNotice, UpdatedToNotice>();
        services.AddQmmView<SelfUpdateDialogViewModel, SelfUpdateDialogView>();
        return services;
    }
}