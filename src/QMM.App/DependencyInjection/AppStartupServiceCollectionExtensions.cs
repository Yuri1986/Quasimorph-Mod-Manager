using Microsoft.Extensions.DependencyInjection;

using QMM.App.ModUpdates.Abstractions;
using QMM.App.Setup.Abstractions;
using QMM.App.Startup.Abstractions;
using QMM.App.Startup.Services;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers what runs once the main window is open: <see cref="IStartupCoordinator" /> and its steps.
/// </summary>
public static class AppStartupServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IStartupCoordinator" />, its <see cref="IStartupStep" />s in the order they run, the
    /// <see cref="IStartupSequence" /> behind the last step, and the <see cref="IFirstRunWizardFollowUp" /> that runs
    /// the coordinator's post-wizard steps. Needs <c>AddQmmAppShell</c>, <c>AddQmmAppInstallation</c>,
    /// <c>AddQmmLibraryView</c>, <c>AddQmmAppModLists</c>, <c>AddQmmAppQueue</c>, <c>AddQmmAppModUpdates</c> and
    /// <c>AddQmmAppSelfUpdate</c> (the <see cref="IStartupSelfUpdateCheck" />).
    /// </summary>
    public static IServiceCollection AddQmmAppStartup(this IServiceCollection services)
    {
        services.AddTransient<IStartupCoordinator, StartupCoordinator>();
        // A factory: the coordinator's steps lead back to the wizard opener, which needs the follow-up.
        services.AddTransient<Func<IStartupCoordinator>>(provider => provider.GetRequiredService<IStartupCoordinator>);
        // The same for the mod update commands, whose guard leads back to the wizard opener too.
        services.AddTransient<Func<IFoundModsSyncOffer>>(provider => provider.GetRequiredService<IFoundModsSyncOffer>);
        services.AddTransient<IFirstRunWizardFollowUp, FirstRunWizardFollowUp>();
        services.AddTransient<IStartupSequence, StartupSequence>();

        // The order of these lines is the order the steps run in. The clean-up and the library scan both work in the
        // mods folder, and the startup sequence's mod update check reads it again, so they run one after another.
        services.AddTransient<IStartupStep, InstallCleanupStartupStep>();
        services.AddTransient<IStartupStep, InactiveSortStartupStep>();
        services.AddTransient<IStartupStep, LibraryStartupStep>();
        services.AddTransient<IStartupStep, ModListsStartupStep>();
        services.AddTransient<IStartupStep, DownloadQueueStartupStep>();
        services.AddTransient<IStartupStep, StartupSequenceStep>();
        return services;
    }
}