using Microsoft.Extensions.DependencyInjection;

using QMM.App.ModUpdates.Abstractions;
using QMM.App.ModUpdates.Services;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.ModUpdates.Views;
using QMM.App.Startup.Abstractions;
using QMM.App.Startup.Services;
using QMM.Core.GitHub.Abstractions;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers mod updates' UI half and the startup sequence (F18): the workflow, the update dialog, the commands
/// behind Mods → Check for mod updates / Update all / Sync all unknown and the rows' Update and Sync, and the startup
/// sequence.
/// </summary>
public static class AppModUpdatesServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IModUpdateWorkflow" />, <see cref="IModUpdatePrompt" />, <see cref="IGitHubRateLimitPrompt" />,
    /// both dialogs' views,
    /// <see cref="ModUpdatesViewModel" />, <see cref="UpdateStripViewModel" /> (also as <see cref="IUpdateStrip" />) and <see cref="IStartupSequence" />. Needs <c>AddQmmModUpdates</c>,
    /// <c>AddQmmLibrary</c>, <c>AddQmmDialogs</c>, <c>AddQmmOperationGuard</c>, <c>AddQmmAppShell</c>,
    /// <c>AddQmmLibraryView</c> and <c>AddQmmAppSelfUpdate</c> (the <see cref="IStartupSelfUpdateCheck" />).
    /// </summary>
    public static IServiceCollection AddQmmAppModUpdates(this IServiceCollection services)
    {
        services.AddTransient<IModUpdatePrompt, DialogModUpdatePrompt>();
        // Singleton: shared state (whether a command runs, the startup note it showed).
        services.AddSingleton<IModUpdateWorkflow, ModUpdateWorkflow>();
        // Singleton: shared state (the busy flag and the step), used by the menu, the rows and the status bar.
        services.AddSingleton<ModUpdatesViewModel>();
        // Singleton: shared state (the update tiles), filled by the workflow and shown by the download strip.
        services.AddSingleton<UpdateStripViewModel>();
        services.AddSingleton<IUpdateStrip>(provider => provider.GetRequiredService<UpdateStripViewModel>());
        services.AddQmmView<ModUpdatesDialogViewModel, ModUpdatesDialogView>();
        services.AddTransient<IGitHubRateLimitPrompt, DialogGitHubRateLimitPrompt>();
        services.AddQmmView<GitHubRateLimitDialogViewModel, GitHubRateLimitDialogView>();
        services.AddTransient<IStartupSequence, StartupSequence>();
        return services;
    }
}