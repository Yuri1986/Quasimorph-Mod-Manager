using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

using Microsoft.Extensions.DependencyInjection;

using QMM.App.DependencyInjection;
using QMM.App.Logging.Abstractions;
using QMM.App.Operations.Abstractions;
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
            // Exit cancels the steps still running before it disposes the services they use.
            var startup = services.GetRequiredService<IStartupCoordinator>();
            var exiting = new CancellationTokenSource();
            window.Opened += async (_, _) => await startup.RunAsync(exiting.Token);
            desktop.Exit += (_, _) =>
            {
                // A step's cancellation callback that throws must not keep the services from being disposed.
                try
                {
                    exiting.Cancel();
                }
                finally
                {
                    services.Dispose();
                    exiting.Dispose();
                }
            };

            if (_options.ExitAfterStartup)
            {
                services.GetRequiredService<ExitAfterStartupBehavior>().Attach(window);
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}