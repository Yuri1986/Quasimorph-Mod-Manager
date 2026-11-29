using Avalonia;

using QMM.App.Startup.Models;
using QMM.App.Startup.Services;
using QMM.Core.Versioning.Services;

using Velopack;

namespace QMM.App;

internal static class Program
{
    // Runs before the IoC container exists, so the parser is created directly (see CLAUDE.md, static classes).
    // Don't use Avalonia, third-party APIs or SynchronizationContext-reliant code before AppMain is called. The one
    // exception is Velopack, which must come first: its installer and updater start QMM with hook arguments and expect
    // it to exit at once (ADR 0007). In a copy Velopack didn't install it does nothing.
    [STAThread]
    public static int Main(string[] args)
    {
        VelopackApp.Build().Run();

        var parser = new StartupOptionsParser();
        var options = parser.Parse(args);
        if (options.ShowVersion)
        {
            Console.Out.WriteLine(new AssemblyVersionProvider().InformationalVersion);
            return 0;
        }

        return BuildAvaloniaApp(options).StartWithClassicDesktopLifetime(args);
    }

    // Used by the visual designer. Don't remove.
    public static AppBuilder BuildAvaloniaApp() => BuildAvaloniaApp(StartupOptions.Default);

    private static AppBuilder BuildAvaloniaApp(StartupOptions options) =>
        AppBuilder.Configure(() => new App(options))
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}