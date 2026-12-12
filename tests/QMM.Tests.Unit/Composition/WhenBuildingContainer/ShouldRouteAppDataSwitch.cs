using Microsoft.Extensions.DependencyInjection;

using QMM.App.Startup.Models;
using QMM.Core.AppData.Abstractions;
using QMM.Tests.Unit.Support.AppData.Services;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldRouteAppDataSwitch : ContainerTestBase
{
    [Test]
    public async Task EveryAppDataPathLiesUnderTheSwitchFolder()
    {
        var appData = Path.Combine(Path.GetTempPath(), "qmm-unit", "app-data");
        using var services = Build(new StartupOptions(false, appData, false));

        var paths = services.GetRequiredService<IAppDataPaths>();

        await Assert.That(paths.Root).IsEqualTo(appData);
        foreach (var path in paths.NamedPaths())
        {
            await Assert.That(path).StartsWith(appData + Path.DirectorySeparatorChar);
        }
    }

    [Test]
    public async Task WithoutTheSwitch_TheAbsolutePlatformFolderIsUsed()
    {
        // Resolves only the paths, so the real <AppData> isn't touched.
        using var services = Build(StartupOptions.Default);

        var root = services.GetRequiredService<IAppDataPaths>().Root;

        await Assert.That(Path.IsPathFullyQualified(root)).IsTrue();
        await Assert.That(Path.GetFileName(root)).IsEqualTo(OperatingSystem.IsLinux() ? "quasimorph-mod-manager" : "QuasimorphModManager");
    }
}