using Microsoft.Extensions.DependencyInjection;

using QMM.App.Dialogs.Models;
using QMM.App.Queue.ViewModels;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.Services;
using QMM.App.WorkshopBrowser.ViewModels;
using QMM.App.WorkshopBrowser.Views;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers the Workshop browser window (F19): the web view, the engine check, the view model, its window and the
/// opener used by the Mods menu and the queue panel; and the page script's host and the Required items offer (F20).
/// </summary>
public static class AppWorkshopBrowserServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IWorkshopWebViewFactory" />, <see cref="IWebViewEngineProbe" />, <see cref="IWebViewEngineCheck" />,
    /// <see cref="WorkshopBrowserViewModel" />, <see cref="IWorkshopBrowserOpener" />, the window's view,
    /// <see cref="IWorkshopPageScriptHost" /> with <c>Assets/workshop.js</c> next to the executable,
    /// <see cref="IInstalledWorkshopItems" />, <see cref="IRequiredItemsOffer" />, <see cref="IRequiredItemsCheck" />,
    /// <see cref="IWorkshopPageMessageHandler" />, <see cref="IWorkshopScriptRunner" />, <see cref="IWorkshopAddQueue" /> and
    /// <see cref="IWorkshopPageActions" />.
    /// Needs <c>AddQmmWorkshopRequirements</c>,
    /// <c>AddQmmWorkshopBrowser</c>, <c>AddQmmPlatformWorkshopBrowser</c>, <c>AddQmmDialogs</c>,
    /// <c>AddQmmOperationGuard</c>, <c>AddQmmAppQueue</c> and <c>AddQmmLibraryView</c>.
    /// </summary>
    public static IServiceCollection AddQmmAppWorkshopBrowser(this IServiceCollection services)
    {
        // Transient: no state; they wrap Avalonia's static engine checks and create web views for their callers.
        services.AddTransient<IWorkshopWebViewFactory, NativeWorkshopWebViewFactory>();
        services.AddTransient<IWebViewEngineProbe, NativeWebViewEngineProbe>();
        // Transient: no state.
        services.AddTransient<IWebViewEngineCheck, WebViewEngineCheck>();
        // Singleton: the window service finds the open window by this instance, and it owns the web view (disposable).
        services.AddSingleton<WorkshopBrowserViewModel>();
        services.AddTransient<IWorkshopBrowserOpener, WorkshopBrowserOpener>();
        // An editable file next to the executable (spec "In-page badges"), so a fix after a Steam redesign needs no
        // C# change.
        services.AddSingleton(new WorkshopScriptLocation(Path.Combine(AppContext.BaseDirectory, "Assets", "workshop.js")));
        // Singletons: the host holds the attached web view, and both subscribe to the queue or the library.
        services.AddSingleton<IWorkshopPageScriptHost, WorkshopPageScriptHost>();
        services.AddSingleton<IInstalledWorkshopItems, LibraryInstalledWorkshopItems>();
        // Transient: no state.
        services.AddTransient<IRequiredItemsOffer, RequiredItemsOffer>();
        services.AddTransient<IRequiredItemsCheck, RequiredItemsCheck>();
        services.AddTransient<IWorkshopPageMessageHandler, WorkshopPageMessageHandler>();
        services.AddTransient<IWorkshopScriptRunner, WorkshopScriptRunner>();
        // Transient: state that belongs to one owner (the chain of its browser's Adds), so each browser gets its own.
        services.AddTransient<IWorkshopAddQueue, WorkshopAddQueue>();
        // Transient: state that belongs to one owner (its browser's pages' required items, and its own Add queue).
        services.AddTransient<IWorkshopPageActions, WorkshopPageActions>();
        // The queue panel's view model is resolved when the window is created, not by the browser's view model, so
        // the queue panel (which opens the browser) and the browser don't depend on each other in a cycle.
        services.AddSingleton(provider => new ViewRegistration(
            typeof(WorkshopBrowserViewModel),
            () => new WorkshopBrowserWindow { Queue = provider.GetRequiredService<DownloadQueueViewModel>() }));
        return services;
    }
}