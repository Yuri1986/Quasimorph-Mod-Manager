using Microsoft.Extensions.DependencyInjection;

using QMM.Core.GameProcess.Abstractions;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Trash.Abstractions;
using QMM.Platform.Linux.Trash.Services;
using QMM.Platform.MacOS.Trash.Services;
using QMM.Platform.Windows.Trash.Services;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveSystemIntegration : ContainerTestBase
{
    [Test]
    public async Task TrashDetectorAndShellLauncher()
    {
        using var services = Build();

        await Assert.That(services.GetService<ITrash>()).IsNotNull();
        await Assert.That(services.GetService<IGameProcessDetector>()).IsNotNull();
        await Assert.That(services.GetService<IShellLauncher>()).IsNotNull();
    }

    [Test]
    public async Task TheOsSystemTrashes_InTheOrderTheyAreTried()
    {
        using var services = Build();

        var types = services.GetServices<ISystemTrash>().Select(trash => trash.GetType()).ToList();

        Type[] expected = OperatingSystem.IsWindows() ? [typeof(WindowsRecycleBin)]
            : OperatingSystem.IsMacOS() ? [typeof(FinderTrash), typeof(MacOSHomeTrash)]
            : [typeof(GioTrash), typeof(FreedesktopHomeTrash)];
        await Assert.That(types).IsEquivalentTo(expected, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }
}