using QMM.Core.GameDetection.Models;
using QMM.Platform.MacOS.GameDetection.Services;

namespace QMM.Tests.Unit.GameDetection.WhenLocatingGameDataOnMacOS;

public class ForUnityNativeDefault : LocatorTestBase
{
    [Test]
    public async Task ApplicationSupportFolder_IsFound()
    {
        var data = AddFolder(Home, "Library", "Application Support", "Magnum Scriptum LTD", "Quasimorph");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo([new DetectedFolder(data, DetectionSource.UnityNativeDefault)]);
    }

    [Test]
    public async Task MissingFolder_FindsNothing()
    {
        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEmpty();
    }

    private MacOSGameDataLocator CreateLocator() => new(FileSystem, Environment, Logger<MacOSGameDataLocator>());
}