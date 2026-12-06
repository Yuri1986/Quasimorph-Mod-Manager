using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

using Microsoft.Extensions.DependencyInjection;

using QMM.App.DependencyInjection;
using QMM.App.Installation.Abstractions;
using QMM.App.Library.ViewModels;
using QMM.App.Logging.Abstractions;
using QMM.App.ModLists.ViewModels;
using QMM.App.Operations.Abstractions;
using QMM.App.Queue.ViewModels;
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
            _ = Task.Run(() => services.GetRequiredService<IStartupInstallCleanup>().RunAsync());
            var window = services.GetRequiredService<MainWindow>();
            desktop.MainWindow = window;
            var library = services.GetRequiredService<LibraryViewModel>();
            window.Opened += async (_, _) => await library.LoadOnStartupAsync();
            // The startup scan is skipped while the settings are invalid; a finished wizard has just made them valid.
            services.GetRequiredService<IFirstRunWizardOpener>().Finished += async (_, _) => await library.LoadOnStartupAsync();
            var modLists = services.GetRequiredService<ModListMenuViewModel>();
            window.Opened += async (_, _) => await modLists.LoadAsync();
            var queue = services.GetRequiredService<DownloadQueueViewModel>();
            window.Opened += async (_, _) => await queue.LoadAsync();
            desktop.Exit += (_, _) => services.Dispose();

            if (_options.ExitAfterStartup)
            {
                services.GetRequiredService<ExitAfterStartupBehavior>().Attach(window);
            }
            else
            {
                window.Opened += async (_, _) => await services.GetRequiredService<IStartupSequence>().RunAsync();
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}