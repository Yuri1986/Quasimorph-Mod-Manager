using Microsoft.Extensions.DependencyInjection;

using QMM.App.Library.Abstractions;
using QMM.App.Library.Services;
using QMM.App.Library.ViewModels;
using QMM.App.Library.Views;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers the library view and the Problems panel (F14).
/// </summary>
public static class LibraryViewServiceCollectionExtensions
{
    /// <summary>
    /// Adds the library view model, its text formatter and the thumbnail loader. Needs <c>AddQmmLibrary</c>,
    /// <c>AddQmmOperationGuard</c>, <c>AddQmmDialogs</c>, <c>AddQmmAppModUpdates</c> and the removal workflow.
    /// </summary>
    public static IServiceCollection AddQmmLibraryView(this IServiceCollection services)
    {
        services.AddTransient<IModDisplayFormatter, ModDisplayFormatter>();
        services.AddTransient<IThumbnailLoader, ThumbnailLoader>();
        // Singleton: requesters and the library must share it.
        services.AddSingleton<ILibraryRefreshRequests, LibraryRefreshRequests>();
        // Singleton: shared state (the rows and problems) and it owns the thumbnails (disposable).
        services.AddSingleton<IStagedLoadOrder, StagedLoadOrder>();
        services.AddSingleton<LibraryViewModel>();
        services.AddQmmView<PlayerLogCheckViewModel, PlayerLogCheckView>();
        return services;
    }
}