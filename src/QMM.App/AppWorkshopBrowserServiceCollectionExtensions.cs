using Microsoft.Extensions.DependencyInjection;

using QMM.App.Dialogs.Models;
using QMM.App.Queue.ViewModels;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.Services;
using QMM.App.WorkshopBrowser.ViewModels;
using QMM.App.WorkshopBrowser.Views;

namespace QMM.App;

/// <summary>
/// Registers the Workshop browser window (F19): the web view, the engine check, the view model, its window and the
/// opener used by the Mods menu and the queue panel.
/// </summary>
public static class AppWorkshopBrowserServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IWorkshopWebViewFactory" />, <see cref="IWebViewEngineProbe" />,
    /// <see cref="WorkshopBrowserViewModel" />, <see cref="IWorkshopBrowserOpener" /> and the window's view. Needs
    /// <c>AddQmmWorkshopBrowser</c>, <c>AddQmmPlatformWorkshopBrowser</c>, <c>AddQmmDialogs</c>,
    /// <c>AddQmmOperationGuard</c> and <c>AddQmmAppQueue</c>.
    /// </summary>
    public static IServiceCollection AddQmmAppWorkshopBrowser(this IServiceCollection services)
    {
        // Transient: no state; they wrap Avalonia's static engine checks and create web views for their callers.
        services.AddTransient<IWorkshopWebViewFactory, NativeWorkshopWebViewFactory>();
        services.AddTransient<IWebViewEngineProbe, NativeWebViewEngineProbe>();
        // Singleton: the window service finds the open window by this instance, and it owns the web view (disposable).
        services.AddSingleton<WorkshopBrowserViewModel>();
        services.AddTransient<IWorkshopBrowserOpener, WorkshopBrowserOpener>();
        // The queue panel's view model is resolved when the window is created, not by the browser's view model, so
        // the queue panel (which opens the browser) and the browser don't depend on each other in a cycle.
        services.AddSingleton(provider => new ViewRegistration(
            typeof(WorkshopBrowserViewModel),
            () => new WorkshopBrowserWindow { Queue = provider.GetRequiredService<DownloadQueueViewModel>() }));
        return services;
    }
}