using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

using Microsoft.Extensions.DependencyInjection;

using QMM.App.DependencyInjection;
using QMM.App.Logging.Abstractions;
using QMM.App.Operations.Abstractions;
using QMM.App.Setup.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.App.Shell.Views;
using QMM.App.Startup.Abstractions;
using QMM.App.Startup.Models;
using QMM.App.Startup.Services;
using QMM.App.Theme.Abstractions;
using QMM.Core.Logging.Abstractions;

namespace QMM.App;

public partial class App : Application
{
    private readonly StartupOptions _options;

    public App(StartupOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
    }

    // Needed by the XAML runtime loader and the designer.
    public App() : this(StartupOptions.Default)
    {
    }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = CompositionRoot.Build(_options, desktop);
            services.GetRequiredService<IUnhandledExceptionLogger>().Attach();
            services.GetRequiredService<ILoggingStartup>().Run();
            services.GetRequiredService<IAppearanceSync>().Start();
            services.GetRequiredService<IStartupStatusNotes>().Publish();
            services.GetRequiredService<ISetupStatusMonitor>().Start();
            var window = services.GetRequiredService<MainWindow>();
            desktop.MainWindow = window;

            // One handler runs every startup step in a fixed order; the coordinator logs a failing step and goes on,
            // so these handlers never throw.
            var startup = services.GetRequiredService<IStartupCoordinator>();
            window.Opened += async (_, _) => await startup.RunAsync();
            // The startup scan is skipped while the settings are invalid; a finished wizard has just made them valid.
            services.GetRequiredService<IFirstRunWizardOpener>().Finished += async (_, _) => await startup.RunAfterFirstRunWizardAsync();
            desktop.Exit += (_, _) => services.Dispose();

            if (_options.ExitAfterStartup)
            {
                services.GetRequiredService<ExitAfterStartupBehavior>().Attach(window);
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}