using Microsoft.Extensions.DependencyInjection;

using QMM.App.Import.Abstractions;
using QMM.App.Import.Services;
using QMM.App.Import.ViewModels;
using QMM.App.Import.Views;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers the archive and folder import's UI half (F16): the workflow, the trust notice, the mod picker and the
/// commands behind Mods → Add from archive / Add folder and dropping on the main window.
/// </summary>
public static class AppImportServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IModImportWorkflow" />, <see cref="IImportOutcomeReporter" />, <see cref="ITrustNotice" />,
    /// <see cref="IModRootSelector" />, the picker's view and <see cref="ModImportViewModel" />. Needs
    /// <c>AddQmmImport</c>, <c>AddQmmInstallation</c>, <c>AddQmmAppInstallation</c>, <c>AddQmmDialogs</c>,
    /// <c>AddQmmOperationGuard</c> and <c>AddQmmLibraryView</c>.
    /// </summary>
    public static IServiceCollection AddQmmAppImport(this IServiceCollection services)
    {
        services.AddTransient<ITrustNotice, SettingsTrustNotice>();
        services.AddTransient<IModRootSelector, DialogModRootSelector>();
        services.AddTransient<IImportOutcomeReporter, ImportOutcomeReporter>();
        services.AddTransient<IModImportWorkflow, ModImportWorkflow>();
        // Singleton: the busy state is shared by the Mods menu and the main window's drop target.
        services.AddSingleton<ModImportViewModel>();
        services.AddQmmView<ModRootPickerViewModel, ModRootPickerView>();
        return services;
    }
}