using Microsoft.Extensions.DependencyInjection;

using QMM.Core.DependencyInjection;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Services;
using QMM.Platform.Shared.DependencyInjection;

namespace QMM.Tests.Integration.Settings;

/// <summary>
/// A real temp <c>&lt;AppData&gt;</c> folder and QMM's real settings registrations; the folder is deleted after each
/// test.
/// </summary>
public abstract class OnDiskSettingsTestBase : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("qmm-it-settings-");

    protected string AppData => Path.Combine(_root.FullName, "app-data");

    protected string SettingsFile => Path.Combine(AppData, "settings.json");

    protected string TempRoot => _root.FullName;

    /// <summary>
    /// Builds a container like the app does, rooted at <see cref="AppData" />.
    /// </summary>
    protected ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddQmmCore();
        services.AddQmmPlatform();
        services.AddQmmAppData(AppData);
        services.AddQmmSettings([]);
        services.AddTransient<IWorkshopUrls, WorkshopUrls>();
        services.AddQmmSteamCmdPlatform();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }

    public void Dispose()
    {
        _root.Delete(recursive: true);
        GC.SuppressFinalize(this);
    }
}