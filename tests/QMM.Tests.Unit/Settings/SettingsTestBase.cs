using System.IO.Abstractions;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using QMM.Core.AppData.Abstractions;
using QMM.Core.DependencyInjection;
using QMM.Core.Host.Abstractions;
using QMM.Core.SteamCmd.Models;
using QMM.Core.Time.Abstractions;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Host.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Settings;

/// <summary>
/// An in-memory file system with an <c>&lt;AppData&gt;</c> folder, and the real settings registrations on top of it.
/// </summary>
public abstract class SettingsTestBase
{
    protected SettingsTestBase()
    {
        Root = FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "qmm-settings");
        AppData = FileSystem.Path.Combine(Root, "app-data");
        SettingsFile = FileSystem.Path.Combine(AppData, "settings.json");
    }

    protected FakeFileSystem FileSystem { get; } = new();

    protected FakeSystemEnvironment Environment { get; } = new();

    /// <summary>
    /// A temp folder of the fake file system that tests put their folders in.
    /// </summary>
    protected string Root { get; }

    protected string AppData { get; }

    protected string SettingsFile { get; }

    /// <summary>
    /// Changes the registrations after the base's own, before <see cref="BuildServices" /> builds the container.
    /// </summary>
    protected Action<IServiceCollection>? ConfigureServices { get; set; }

    /// <summary>
    /// Returns <paramref name="parts" /> joined under <see cref="Root" />.
    /// </summary>
    protected string PathUnderRoot(params string[] parts) => FileSystem.Path.Combine([Root, .. parts]);

    /// <summary>
    /// Creates the folder <paramref name="parts" /> under <see cref="Root" /> and returns its path.
    /// </summary>
    protected string CreateFolder(params string[] parts)
    {
        var path = PathUnderRoot(parts);
        FileSystem.Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>
    /// Creates an empty file <paramref name="name" /> in <paramref name="folder" />.
    /// </summary>
    protected void CreateFile(string folder, string name)
    {
        FileSystem.Directory.CreateDirectory(folder);
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(folder, name), string.Empty);
    }

    protected void WriteSettingsFile(string json)
    {
        FileSystem.Directory.CreateDirectory(AppData);
        FileSystem.File.WriteAllText(SettingsFile, json);
    }

    protected string ReadSettingsFile() => FileSystem.File.ReadAllText(SettingsFile);

    /// <summary>
    /// Builds a container with the settings registrations over the fakes.
    /// </summary>
    protected ServiceProvider BuildServices(params string[] settingArguments)
    {
        var location = Substitute.For<IAppDataLocation>();
        location.GetDefaultRoot().Returns(AppData);
        var steamCmd = new SteamCmdPlatform("steamcmd.sh", new Uri("https://steamcmd.invalid/steamcmd.tar.gz"), null);

        var services = new ServiceCollection();
        services.AddQmmCore();
        services.AddQmmAppData(null);
        services.AddQmmSettings(settingArguments);
        services.AddTransient<IWorkshopUrls, WorkshopUrls>();
        services.AddSingleton<IFileSystem>(FileSystem);
        services.AddSingleton<IClock>(new FakeClock());
        services.AddSingleton<ISystemEnvironment>(Environment);
        services.AddSingleton(location);
        services.AddSingleton(steamCmd);
        ConfigureServices?.Invoke(services);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }
}