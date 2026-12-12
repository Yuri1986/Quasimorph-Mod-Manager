using Microsoft.Extensions.DependencyInjection;

using QMM.App.ModLists.Abstractions;
using QMM.App.ModLists.Services;
using QMM.App.ModLists.ViewModels;
using QMM.App.ModLists.Views;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers the top bar's Mod list ▾: the lists of this run, the menu and the list name dialog. Needs
/// <c>AddQmmModLists()</c>, the library view and the dialogs.
/// </summary>
public static class AppModListsServiceCollectionExtensions
{
    /// <summary>
    /// Adds the mod-list session, menu and dialog.
    /// </summary>
    public static IServiceCollection AddQmmAppModLists(this IServiceCollection services)
    {
        services.AddSingleton<IModListSession, ModListSession>();
        services.AddSingleton<ICurrentListTracker, CurrentListTracker>();
        services.AddTransient<IModListFileTransfer, ModListFileTransfer>();
        services.AddTransient<IMissingModsOffer, MissingModsOffer>();
        services.AddTransient<IModListSaveReporter, ModListSaveReporter>();
        services.AddSingleton<ICurrentListSync, CurrentListSync>();
        services.AddTransient<IModListSwitchWorkflow, ModListSwitchWorkflow>();
        services.AddSingleton<ModListMenuViewModel>();
        services.AddQmmView<ModListNameViewModel, ModListNameView>();
        return services;
    }
}