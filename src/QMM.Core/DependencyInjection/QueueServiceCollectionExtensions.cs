using Microsoft.Extensions.DependencyInjection;

using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Services;
using QMM.Core.Workshop.Abstractions;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the download queue and the Add by ID/URL classifier (F13). Needs <c>AddQmmCore()</c>,
/// <c>AddQmmAppData()</c>, <c>AddQmmSettings()</c>, <c>AddQmmLibrary()</c>, <c>AddQmmInstallation()</c>,
/// <c>AddQmmWorkshop()</c> (the <see cref="IWorkshopItemsInstaller" />), <c>AddQmmWorkshopApi()</c>,
/// <c>AddQmmGitHub()</c> (the <c>IGitHubUrls</c>) and an <c>IFileSystem</c>.
/// </summary>
public static class QueueServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IModInputClassifier" />, <see cref="IDownloadQueue" />,
    /// <see cref="IWorkshopCollectionExpander" />, <see cref="IWorkshopQueueCandidateResolver" />,
    /// <see cref="IQueueStatusResolver" />, <see cref="IQueueActivity" /> and <see cref="IDownloadQueueRunner" />.
    /// </summary>
    public static IServiceCollection AddQmmQueue(this IServiceCollection services)
    {
        services.AddTransient<IModInputClassifier, ModInputClassifier>();
        services.AddTransient<IWorkshopCollectionExpander, WorkshopCollectionExpander>();
        services.AddTransient<IWorkshopQueueCandidateResolver, WorkshopQueueCandidateResolver>();
        services.AddTransient<IQueueStatusResolver, QueueStatusResolver>();
        services.AddTransient<IDownloadQueueRunner, DownloadQueueRunner>();
        // Singleton: it holds which entries the running download works on, shared by the runners and the panel.
        services.AddSingleton<IQueueActivity, QueueActivity>();
        // Singleton: it holds the entries and owns the lock that serializes queue.json writes (a disposable).
        services.AddSingleton<IDownloadQueue, DownloadQueue>();
        return services;
    }
}