using Avalonia.Controls.ApplicationLifetimes;

using Microsoft.Extensions.DependencyInjection;

using QMM.App.Lifetime.Abstractions;
using QMM.App.Lifetime.Services;
using QMM.App.Shell.ViewModels;
using QMM.App.Shell.Views;
using QMM.App.Startup.Models;
using QMM.App.Startup.Services;

namespace QMM.App;

/// <summary>
/// Registers the app shell: lifetime, startup options and the main window.
/// </summary>
public static class AppServiceCollectionExtensions
{
    /// <summary>
    /// Adds the desktop lifetime, the parsed startup options and the main window with its view model.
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

        services.AddTransient<MainWindowViewModel>();
        services.AddTransient(provider => new MainWindow
        {
            DataContext = provider.GetRequiredService<MainWindowViewModel>(),
        });

        return services;
    }
}