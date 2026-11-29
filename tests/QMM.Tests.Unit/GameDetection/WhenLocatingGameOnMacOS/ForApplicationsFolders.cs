using QMM.Core.GameDetection.Models;
using QMM.Platform.MacOS.GameDetection.Services;

namespace QMM.Tests.Unit.GameDetection.WhenLocatingGameOnMacOS;

public class ForApplicationsFolders : LocatorTestBase
{
    private static readonly string SystemApplications =
        Path.Combine(Path.GetPathRoot(Home)!, "Applications", "Quasimorph.app");

    [Test]
    public async Task SystemApplications_ComesBeforeUserApplications()
    {
        FileSystem.Directory.CreateDirectory(SystemApplications);
        var user = AddFolder(Home, "Applications", "Quasimorph.app");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo(
        [
            new DetectedFolder(SystemApplications, DetectionSource.ApplicationsFolder),
            new DetectedFolder(user, DetectionSource.ApplicationsFolder),
        ]);
    }

    [Test]
    public async Task UserApplications_IsFound()
    {
        var user = AddFolder(Home, "Applications", "Quasimorph.app");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo([new DetectedFolder(user, DetectionSource.ApplicationsFolder)]);
    }

    // No native macOS build is confirmed (spec). Then nothing is found and the user sets the folder manually.
    [Test]
    public async Task NoNativeBuild_FindsNothingWithoutWarnings()
    {
        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEmpty();
        await Assert.That(Warnings).IsEmpty();
    }

    private MacOSGameLocator CreateLocator() => new(FileSystem, Environment, Logger<MacOSGameLocator>());
}