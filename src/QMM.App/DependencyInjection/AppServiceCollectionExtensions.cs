using Avalonia.Controls.ApplicationLifetimes;

using Microsoft.Extensions.DependencyInjection;

using QMM.App.Lifetime.Abstractions;
using QMM.App.Lifetime.Services;
using QMM.App.Shell.Abstractions;
using QMM.App.Shell.Services;
using QMM.App.Shell.ViewModels;
using QMM.App.Shell.Views;
using QMM.App.Startup.Models;
using QMM.App.Startup.Services;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers the app shell: lifetime, startup options, the main window and its parts (F06).
/// </summary>
public static class AppServiceCollectionExtensions
{
    /// <summary>
    /// Adds the desktop lifetime, the parsed startup options, the status bar notes and the main window with its view
    /// models. Needs <c>AddQmmDialogs</c> and <c>AddQmmLogging</c>.
    /// </summary>
    public static IServiceCollection AddQmmAppShell(
        this IServiceCollection services,
        StartupOptions options,
        IClassicDesktopStyleApplicationLifetime lifetime)
    {
        services.AddSingleton(options);
        services.AddSingleton(lifetime);
        services.AddTransient<IApplicationLifetimeService, DesktopApplicationLifetimeService>();
        services.AddTransient<ExitAfterStartupBehavior>();

        // Singleton: shared state (the notes, the banner's settings) or a feed subscription (disposable).
        services.AddSingleton<IStatusNotes, StatusNotes>();
        services.AddSingleton<SetupBannerViewModel>();
        services.AddSingleton<ISetupBanner>(provider => provider.GetRequiredService<SetupBannerViewModel>());
        services.AddSingleton<LogPaneViewModel>();
        services.AddTransient<IStartupStatusNotes, StartupStatusNotes>();
        services.AddTransient<IClipboardService, AvaloniaClipboardService>();
        services.AddTransient<ILogExporter, LogExporter>();

        services.AddTransient<FileMenuViewModel>();
        services.AddTransient<ModsMenuViewModel>();
        services.AddTransient<GameMenuViewModel>();
        services.AddTransient<HelpMenuViewModel>();
        services.AddTransient<TopBarViewModel>();
        services.AddTransient<StatusBarViewModel>();
        services.AddSingleton<PaneLayoutViewModel>();
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient(provider => new MainWindow
        {
            DataContext = provider.GetRequiredService<MainWindowViewModel>(),
        });

        return services;
    }
}