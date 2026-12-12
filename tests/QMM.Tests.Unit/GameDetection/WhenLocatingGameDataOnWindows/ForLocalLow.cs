using QMM.Core.GameDetection.Models;
using QMM.Platform.Windows.GameDetection.Services;
using QMM.Tests.Common.AppData.Services;

namespace QMM.Tests.Unit.GameDetection.WhenLocatingGameDataOnWindows;

// Spec acceptance test 1 (detection part): the LocalLow game data folder.
public class ForLocalLow : LocatorTestBase
{
    [Test]
    public async Task ExistingFolder_IsFound()
    {
        var data = AddFolder(Home, "AppData", "LocalLow", "Magnum Scriptum LTD", "Quasimorph");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo([new DetectedFolder(data, DetectionSource.WindowsLocalLow)]);
    }

    [Test]
    public async Task MissingFolder_FindsNothing()
    {
        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEmpty();
    }

    private WindowsGameDataLocator CreateLocator() =>
        new(
            FileSystem,
            new FixedAppDataLocation(Home) { PathComparison = StringComparison.OrdinalIgnoreCase },
            Environment,
            Logger<WindowsGameDataLocator>());
}