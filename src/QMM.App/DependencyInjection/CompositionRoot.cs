using Avalonia.Controls.ApplicationLifetimes;

using Microsoft.Extensions.DependencyInjection;

using QMM.App.Startup.Models;
using QMM.Core.DependencyInjection;
using QMM.Platform.Shared.DependencyInjection;

namespace QMM.App.DependencyInjection;

/// <summary>
/// The single place where QMM's services are composed. Each feature registers its services through its own
/// <c>AddQmmXxx()</c> extension method, one line here per feature.
/// </summary>
public static class CompositionRoot
{
    /// <summary>
    /// Builds the service provider for a desktop run.
    /// </summary>
    public static ServiceProvider Build(StartupOptions options, IClassicDesktopStyleApplicationLifetime lifetime)
    {
        var services = new ServiceCollection();
        Register(services, options, lifetime);

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }

    /// <summary>
    /// Adds every feature's services to <paramref name="services" />, one line per feature.
    /// </summary>
    public static void Register(
        IServiceCollection services,
        StartupOptions options,
        IClassicDesktopStyleApplicationLifetime lifetime)
    {
        ArgumentNullException.ThrowIfNull(options);

        services.AddQmmCore();
        services.AddQmmPlatform();
        services.AddQmmAppData(options.AppDataPath);
        services.AddQmmGameDetection();
        services.AddQmmSystemIntegration();
        services.AddQmmPlatformSystemIntegration();
        services.AddQmmSettings(options.SettingArguments);
        services.AddQmmSteamCmdPlatform();
        services.AddQmmSteamCmd();
        services.AddQmmWorkshopApi();
        services.AddQmmAuthors();
        services.AddQmmWorkshopRequirements();
        services.AddQmmLibrary();
        services.AddQmmModPrefs();
        services.AddQmmLoadOrder();
        services.AddQmmLoadFailures();
        services.AddQmmModLists();
        services.AddQmmInstallation();
        services.AddQmmImport();
        services.AddQmmWorkshop();
        services.AddQmmQueue();
        services.AddQmmPlatformSecrets();
        services.AddQmmGitHubTestApi(options.GitHubApi);
        services.AddQmmGitHub();
        services.AddQmmModUpdates();
        services.AddQmmSelfUpdate();
        services.AddQmmPlatformInstaller();
        services.AddQmmPlatformDesktopIntegration();
        services.AddQmmPlatformSelfRemoval();
        services.AddQmmWorkshopBrowser();
        services.AddQmmPlatformWorkshopBrowser();
        services.AddQmmOperations();
        services.AddQmmGameLaunch();
        services.AddQmmPlatformGameLaunch();
        services.AddQmmLogging();
        services.AddQmmPlatformLogging();
        services.AddQmmAppLogging();
        services.AddQmmDialogs();
        services.AddQmmAppShell(options, lifetime);
        services.AddQmmOperationGuard();
        services.AddQmmSettingsUi();
        services.AddQmmAppInstallation();
        services.AddQmmLibraryView();
        services.AddQmmAppImport();
        services.AddQmmAppBackup();
        services.AddQmmAppQueue();
        services.AddQmmAppGitHub();
        services.AddQmmAppModUpdates();
        services.AddQmmAppSelfUpdate();
        services.AddQmmAppInstaller();
        services.AddQmmAppDesktopIntegration();
        services.AddQmmAppSelfRemoval();
        services.AddQmmAppWorkshopBrowser();
        services.AddQmmAppModLists();
        services.AddQmmAppTheme();
        services.AddQmmAppStartup();
    }
}