using Microsoft.Extensions.DependencyInjection;

using QMM.App.Queue.Abstractions;
using QMM.App.Queue.Services;
using QMM.App.Queue.ViewModels;
using QMM.App.Queue.Views;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers the download queue's UI half (F13): the Add by ID/URL and Download queue workflows, the dialog's view
/// and the queue panel's view model.
/// </summary>
public static class AppQueueServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IAddToQueueWorkflow" />, <see cref="IDownloadQueueWorkflow" />, the Add by ID/URL view and
    /// <see cref="DownloadQueueViewModel" />. Needs <c>AddQmmQueue</c>, <c>AddQmmDialogs</c>, <c>AddQmmAppShell</c>,
    /// <c>AddQmmOperationGuard</c> and <c>AddQmmLibraryView</c>.
    /// </summary>
    public static IServiceCollection AddQmmAppQueue(this IServiceCollection services)
    {
        services.AddTransient<IAddToQueueWorkflow, AddToQueueWorkflow>();
        services.AddTransient<IDownloadQueueWorkflow, DownloadQueueWorkflow>();
        // Singleton: the entries and busy state are shared by the Mods menu and the panel, and it subscribes to the
        // queue and the library (a disposable).
        services.AddSingleton<DownloadQueueViewModel>();
        services.AddQmmView<AddByIdViewModel, AddByIdView>();
        return services;
    }
}