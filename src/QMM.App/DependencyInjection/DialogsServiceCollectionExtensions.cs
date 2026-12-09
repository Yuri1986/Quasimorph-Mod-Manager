using Avalonia.Controls;

using Microsoft.Extensions.DependencyInjection;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.Services;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Dialogs.Views;
using QMM.App.Threading.Abstractions;
using QMM.App.Threading.Services;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers dialogs, secondary windows, file pickers and the UI dispatcher (F06).
/// </summary>
public static class DialogsServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IDialogService" />, <see cref="IWindowService" />, <see cref="IFilePickerService" />,
    /// <see cref="IBatchResultReporter" />, <see cref="IShortListFormatter" />, <see cref="IUiDispatcher" />,
    /// <see cref="IExclusiveGate" />, <see cref="IDebouncer" />, <see cref="IElapsedProgressFactory" /> and the message dialog's view. Needs the desktop lifetime (<c>AddQmmAppShell</c>) and
    /// <see cref="TimeProvider" /> (<c>AddQmmCore</c>).
    /// </summary>
    public static IServiceCollection AddQmmDialogs(this IServiceCollection services)
    {
        // Transient: no state of their own; they wrap Avalonia's static dispatcher and the lifetime's windows.
        services.AddTransient<IUiDispatcher, AvaloniaUiDispatcher>();
        // Transient: every owner (the singleton window openers, the QMM update check) gets a gate of its own.
        services.AddTransient<IExclusiveGate, ExclusiveGate>();
        // Transient: every owner (each settings form) gets its own; nothing to dispose.
        services.AddTransient<IDebouncer, UiDebouncer>();
        // Transient: holds nothing; each ElapsedProgress it starts belongs to (and is disposed by) its caller.
        services.AddTransient<IElapsedProgressFactory, ElapsedProgressFactory>();
        services.AddTransient<IViewFactory, ViewFactory>();
        services.AddTransient<IWindowOwnerProvider, DesktopWindowOwnerProvider>();
        services.AddTransient<IDialogService, AvaloniaDialogService>();
        services.AddTransient<IWindowService, AvaloniaWindowService>();
        services.AddTransient<IFilePickerService, AvaloniaFilePickerService>();
        services.AddTransient<IBatchResultReporter, BatchResultReporter>();
        services.AddTransient<IShortListFormatter, ShortListFormatter>();

        services.AddQmmView<MessageDialogViewModel, MessageDialogView>();
        return services;
    }

    /// <summary>
    /// Registers <typeparamref name="TView" /> as the view of <typeparamref name="TViewModel" /> for
    /// <see cref="IDialogService" /> (a control) and <see cref="IWindowService" /> (a window).
    /// </summary>
    public static IServiceCollection AddQmmView<TViewModel, TView>(this IServiceCollection services)
        where TView : Control, new()
    {
        services.AddSingleton(new ViewRegistration(typeof(TViewModel), () => new TView()));
        return services;
    }
}