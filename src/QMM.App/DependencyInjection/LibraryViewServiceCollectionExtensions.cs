using Microsoft.Extensions.DependencyInjection;

using QMM.App.Library.Abstractions;
using QMM.App.Library.Services;
using QMM.App.Library.ViewModels;
using QMM.App.Library.Views;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers the library view and its details panel (F14).
/// </summary>
public static class LibraryViewServiceCollectionExtensions
{
    /// <summary>
    /// Adds the library view model with its details panel, scan coordinator and selection factories, row factory and decorator, staged load-order editor, Clean up
    /// and Player.log workflows, text formatter and thumbnail loader. Needs <c>AddQmmLibrary</c>,
    /// <c>AddQmmOperationGuard</c>, <c>AddQmmDialogs</c>, <c>AddQmmAppModUpdates</c> and the removal workflow.
    /// </summary>
    public static IServiceCollection AddQmmLibraryView(this IServiceCollection services)
    {
        services.AddTransient<IModLabelFormatter, ModLabelFormatter>();
        services.AddTransient<IModStateFormatter, ModStateFormatter>();
        services.AddTransient<ILocalTimeFormatter, LocalTimeFormatter>();
        services.AddTransient<IThumbnailLoader, ThumbnailLoader>();
        services.AddTransient<IModRowDecorator, ModRowDecorator>();
        services.AddTransient<IModRowOrdering, ModRowOrdering>();
        services.AddTransient<IInactiveSortSettings, InactiveSortSettings>();
        // Transient: the authors' names belong to the one sort menu that takes them.
        services.AddTransient<IModAuthorSortNames, ModAuthorSortNames>();
        // Transient: the folders selected this run belong to the one library that takes it.
        services.AddTransient<IModRowFactory, ModRowFactory>();
        services.AddTransient<IStagedOrderEditor, StagedOrderEditor>();
        services.AddTransient<IModDetailsViewModelFactory, ModDetailsViewModelFactory>();
        services.AddTransient<IModListCleanUpWorkflow, ModListCleanUpWorkflow>();
        services.AddTransient<IPlayerLogCheckWorkflow, PlayerLogCheckWorkflow>();
        // Transient: holds no state; the coordinators it creates belong to (and are disposed by) the library.
        services.AddTransient<ILibraryScanCoordinatorFactory, LibraryScanCoordinatorFactory>();
        // Transient: holds no state; the selection it creates belongs to (and is disposed by) the library.
        services.AddTransient<ILibrarySelectionFactory, LibrarySelectionFactory>();
        // Singleton: requesters and the library must share it.
        services.AddSingleton<ILibraryRefreshRequests, LibraryRefreshRequests>();
        // Singleton: shared state (the staged edits), read by the library and the mod lists.
        services.AddSingleton<IStagedLoadOrder, StagedLoadOrder>();
        // Singleton: the one library of the main window. It owns its details panel (a disposable that holds the
        // selected mod's thumbnail), its scan coordinator (state: the pending scan; listens to the refresh
        // requests) and its selection (listens to its two lists), each created through its factory and disposed with it. The narrow interfaces are the
        // same instance, never a second library.
        services.AddSingleton<LibraryViewModel>();
        // The sort menu sorts the library's Inactive list (issue #177); the library owns the list.
        services.AddSingleton<ISortableModList>(provider => provider.GetRequiredService<LibraryViewModel>().Inactive);
        services.AddSingleton<InactiveSortViewModel>();
        services.AddSingleton<IInactiveListSort>(provider => provider.GetRequiredService<InactiveSortViewModel>());
        services.AddSingleton<ILibraryState>(provider => provider.GetRequiredService<LibraryViewModel>());
        services.AddSingleton<ILibraryCommands>(provider => provider.GetRequiredService<LibraryViewModel>());
        services.AddQmmView<PlayerLogCheckViewModel, PlayerLogCheckView>();
        return services;
    }
}