using Microsoft.Extensions.DependencyInjection;

using QMM.App.Game.Abstractions;
using QMM.App.Game.Services;
using QMM.App.Help.ViewModels;
using QMM.App.Help.Views;
using QMM.App.Settings.Abstractions;
using QMM.App.Settings.Services;
using QMM.App.Settings.ViewModels;
using QMM.App.Settings.Views;
using QMM.App.Setup.Abstractions;
using QMM.App.Setup.Services;
using QMM.App.Setup.ViewModels;
using QMM.App.Setup.Views;
using QMM.App.Shell.Abstractions;
using QMM.App.Shell.Services;
using QMM.App.SteamCmd.ViewModels;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers the Settings window, the first-run wizard with "Download SteamCMD" (F11), and the Game and Help menu
/// actions (F08).
/// </summary>
public static class SettingsUiServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="ISettingsWindowOpener" />, <see cref="IFirstRunWizardOpener" />, <see cref="IFirstRunCheck" />,
    /// <see cref="IGameActions" />, <see cref="IFolderOpener" />, <see cref="IPageOpener" />, <see cref="ILogFileOpener" />
    /// and the views of the Settings window, the wizard and About. Needs <c>AddQmmSettings</c>, <c>AddQmmGameDetection</c>, <c>AddQmmGameLaunch</c>, <c>AddQmmDialogs</c>,
    /// <c>AddQmmOperationGuard</c>, <c>AddQmmSteamCmd</c> and <c>AddQmmAppStartup</c> (the wizard's follow-up).
    /// </summary>
    public static IServiceCollection AddQmmSettingsUi(this IServiceCollection services)
    {
        services.AddTransient<ISettingEditorFactory, SettingEditorFactory>();
        services.AddTransient<ISettingsDraftValidator, SettingsDraftValidator>();
        services.AddTransient<ISettingsFormSaver, SettingsFormSaver>();
        services.AddTransient<IFormFolderCreator, FormFolderCreator>();
        // Transient: one per form; it holds only that form's download state.
        services.AddTransient<SteamCmdDownloadViewModel>();
        // A new view model per opening, which its opener disposes once the window has closed, so the forms themselves are
        // not registered (a disposable is never transient). The factory also breaks the cycle guard → settings window →
        // game actions.
        services.AddTransient<Func<SettingsWindowViewModel>>(provider =>
            () => ActivatorUtilities.CreateInstance<SettingsWindowViewModel>(provider));
        services.AddTransient<Func<FirstRunWizardViewModel>>(provider =>
            () => ActivatorUtilities.CreateInstance<FirstRunWizardViewModel>(provider));

        // Singletons: each remembers whether its window is open.
        services.AddSingleton<ISettingsWindowOpener, SettingsWindowOpener>();
        services.AddSingleton<IFirstRunWizardOpener, FirstRunWizardOpener>();
        services.AddTransient<IFirstRunCheck, FirstRunCheck>();

        services.AddTransient<IFolderOpener, FolderOpener>();
        services.AddTransient<IPageOpener, PageOpener>();
        services.AddTransient<ILogFileOpener, LogFileOpener>();
        services.AddTransient<IGameActions, GameActions>();

        services.AddQmmView<SettingsWindowViewModel, SettingsWindowView>();
        services.AddQmmView<FirstRunWizardViewModel, FirstRunWizardView>();
        services.AddQmmView<AboutViewModel, AboutView>();
        return services;
    }
}