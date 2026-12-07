using Microsoft.Extensions.DependencyInjection;

using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Services;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the download queue, the Add by ID/URL classifier and the Workshop install source (F13). Needs
/// <c>AddQmmCore()</c>, <c>AddQmmAppData()</c>, <c>AddQmmSettings()</c>, <c>AddQmmLibrary()</c>,
/// <c>AddQmmInstallation()</c>, <c>AddQmmSteamCmd()</c>, <c>AddQmmWorkshopApi()</c> and an <c>IFileSystem</c>.
/// </summary>
public static class QueueServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IModInputClassifier" />, <see cref="IDownloadQueue" />,
    /// <see cref="IWorkshopCollectionExpander" />, <see cref="IWorkshopQueueCandidateResolver" />,
    /// <see cref="IQueueStatusResolver" />,
    /// <see cref="IWorkshopModSourceFactory" />, <see cref="IWorkshopInstallPlanner" />, <see cref="IWorkshopItemsInstaller" /> and <see cref="IDownloadQueueRunner" />.
    /// </summary>
    public static IServiceCollection AddQmmQueue(this IServiceCollection services)
    {
        services.AddTransient<IModInputClassifier, ModInputClassifier>();
        services.AddTransient<IWorkshopCollectionExpander, WorkshopCollectionExpander>();
        services.AddTransient<IWorkshopQueueCandidateResolver, WorkshopQueueCandidateResolver>();
        services.AddTransient<IQueueStatusResolver, QueueStatusResolver>();
        services.AddTransient<IWorkshopModSourceFactory, WorkshopModSourceFactory>();
        services.AddTransient<IWorkshopInstallPlanner, WorkshopInstallPlanner>();
        services.AddTransient<IWorkshopItemsInstaller, WorkshopItemsInstaller>();
        services.AddTransient<IDownloadQueueRunner, DownloadQueueRunner>();
        // Singleton: it holds the entries and owns the lock that serializes queue.json writes (a disposable).
        services.AddSingleton<IDownloadQueue, DownloadQueue>();
        return services;
    }
}