using Microsoft.Extensions.DependencyInjection;

using QMM.App.ModUpdates.Abstractions;
using QMM.App.ModUpdates.Services;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.ModUpdates.Views;
using QMM.App.Startup.Abstractions;
using QMM.App.Startup.Services;
using QMM.Core.GitHub.Abstractions;

namespace QMM.App;

/// <summary>
/// Registers mod updates' UI half and the startup sequence (F18): the workflow, the update dialog, the commands
/// behind Mods → Check for mod updates / Update all / Sync all unknown and the rows' Update and Sync, and the startup
/// sequence with its self-update placeholder.
/// </summary>
public static class AppModUpdatesServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IModUpdateWorkflow" />, <see cref="IModUpdatePrompt" />, <see cref="IGitHubRateLimitPrompt" />,
    /// both dialogs' views,
    /// <see cref="ModUpdatesViewModel" />, <see cref="IStartupSequence" /> and a placeholder
    /// <see cref="IStartupSelfUpdateCheck" /> (F22 replaces it). Needs <c>AddQmmModUpdates</c>, <c>AddQmmLibrary</c>,
    /// <c>AddQmmDialogs</c>, <c>AddQmmOperationGuard</c>, <c>AddQmmAppShell</c> and <c>AddQmmLibraryView</c>.
    /// </summary>
    public static IServiceCollection AddQmmAppModUpdates(this IServiceCollection services)
    {
        services.AddTransient<IModUpdatePrompt, DialogModUpdatePrompt>();
        // Singleton: shared state (whether a command runs, the startup note it showed).
        services.AddSingleton<IModUpdateWorkflow, ModUpdateWorkflow>();
        // Singleton: shared state (the busy flag and the step), used by the menu, the rows and the status bar.
        services.AddSingleton<ModUpdatesViewModel>();
        services.AddQmmView<ModUpdatesDialogViewModel, ModUpdatesDialogView>();
        services.AddTransient<IGitHubRateLimitPrompt, DialogGitHubRateLimitPrompt>();
        services.AddQmmView<GitHubRateLimitDialogViewModel, GitHubRateLimitDialogView>();
        services.AddTransient<IStartupSelfUpdateCheck, NoStartupSelfUpdateCheck>();
        services.AddTransient<IStartupSequence, StartupSequence>();
        return services;
    }
}