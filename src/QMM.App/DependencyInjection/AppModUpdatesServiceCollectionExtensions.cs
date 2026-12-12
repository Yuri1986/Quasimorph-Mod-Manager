using Microsoft.Extensions.DependencyInjection;

using QMM.App.ModUpdates.Abstractions;
using QMM.App.ModUpdates.Services;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.ModUpdates.Views;
using QMM.Core.GitHub.Abstractions;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers mod updates' UI half (F18): the workflow, the update dialog and the commands behind Mods → Check for mod
/// updates / Update all / Sync all unknown and the rows' Update and Sync.
/// </summary>
public static class AppModUpdatesServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IModUpdateWorkflow" />, <see cref="IModPinWorkflow" />, <see cref="IModUpdatePrompt" />, <see cref="IGitHubRateLimitPrompt" />,
    /// both dialogs' views, <see cref="ModUpdatesViewModel" /> (also as <see cref="IModRowUpdates" /> and
    /// <see cref="IFoundModsSyncOffer" />) and <see cref="UpdateStripViewModel" /> (also as <see cref="IUpdateStrip" /> and
    /// <see cref="IUpdateStripTiles" />).
    /// Needs <c>AddQmmModUpdates</c>, <c>AddQmmGitHub</c>, <c>AddQmmLibrary</c>, <c>AddQmmDialogs</c>, <c>AddQmmOperationGuard</c>,
    /// <c>AddQmmAppShell</c> and <c>AddQmmLibraryView</c>.
    /// </summary>
    public static IServiceCollection AddQmmAppModUpdates(this IServiceCollection services)
    {
        services.AddTransient<IModUpdatePrompt, DialogModUpdatePrompt>();
        services.AddTransient<IModUpdateWorkflow, ModUpdateWorkflow>();
        services.AddTransient<IModPinWorkflow, ModPinWorkflow>();
        services.AddTransient<IModUpdateRun, ModUpdateRun>();
        // Singleton: shared state (the startup note it showed, which the next successful check removes).
        services.AddSingleton<IModUpdateCheck, ModUpdateCheck>();
        // Singleton: shared state (the busy flag and the step), used by the menu, the rows and the status bar.
        services.AddSingleton<ModUpdatesViewModel>();
        services.AddSingleton<IModRowUpdates>(provider => provider.GetRequiredService<ModUpdatesViewModel>());
        services.AddSingleton<IFoundModsSyncOffer>(provider => provider.GetRequiredService<ModUpdatesViewModel>());
        // Singleton: shared state (the update tiles), filled by the workflow and shown by the download strip.
        services.AddSingleton<UpdateStripViewModel>();
        services.AddSingleton<IUpdateStrip>(provider => provider.GetRequiredService<UpdateStripViewModel>());
        services.AddSingleton<IUpdateStripTiles>(provider => provider.GetRequiredService<UpdateStripViewModel>());
        services.AddQmmView<ModUpdatesDialogViewModel, ModUpdatesDialogView>();
        services.AddTransient<IGitHubRateLimitPrompt, DialogGitHubRateLimitPrompt>();
        services.AddQmmView<GitHubRateLimitDialogViewModel, GitHubRateLimitDialogView>();
        return services;
    }
}