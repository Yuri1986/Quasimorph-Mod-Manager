using QMM.Core.GameDetection.Models;
using QMM.Tests.Common.AppData.Services;

namespace QMM.Tests.Unit.GameDetection.WhenLocatingGameOnWindows;

// Spec acceptance test 1 (detection part): the game folder comes from the GOG registry key.
public class ForGogRegistry : WindowsLocatorTestBase
{
    [Test]
    public async Task Wow64Key_IsFirstCandidate()
    {
        var install = AddFolder(DriveD, "Games", "Quasimorph");
        Registry.WithValue(Wow64Key, "path", install);

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo([new DetectedFolder(install, DetectionSource.GogRegistry)]);
    }

    [Test]
    public async Task NativeKey_IsUsedWhenWow64KeyIsMissing()
    {
        var install = AddFolder(DriveD, "Quasimorph");
        Registry.WithValue(NativeKey, "path", install);

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo([new DetectedFolder(install, DetectionSource.GogRegistry)]);
    }

    [Test]
    public async Task SameFolderInBothKeys_IsListedOnce()
    {
        var install = AddFolder(DriveD, "Quasimorph");
        Registry.WithValue(Wow64Key, "path", install).WithValue(NativeKey, "path", install);

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).Count().IsEqualTo(1);
    }

    [Test]
    public async Task SameFolderInAnotherCase_IsListedOnceWhereTheOsIgnoresCase()
    {
        var install = AddFolder(DriveD, "Quasimorph");
        var otherCase = AddFolder(DriveD, "QUASIMORPH");
        Registry.WithValue(Wow64Key, "path", install).WithValue(NativeKey, "path", otherCase);

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo([new DetectedFolder(install, DetectionSource.GogRegistry)]);
    }

    [Test]
    public async Task FoldersDifferingInCase_AreBothListedWhereTheOsComparesPathsOrdinally()
    {
        Location = new FixedAppDataLocation(Home) { PathComparison = StringComparison.Ordinal };
        var install = AddFolder(DriveD, "Quasimorph");
        var otherCase = AddFolder(DriveD, "QUASIMORPH");
        Registry.WithValue(Wow64Key, "path", install).WithValue(NativeKey, "path", otherCase);

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).Count().IsEqualTo(2);
    }

    [Test]
    public async Task FolderThatNoLongerExists_IsSkipped()
    {
        Registry.WithValue(Wow64Key, "path", Path.Combine(DriveD, "Deleted", "Quasimorph"));

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEmpty();
    }

    [Test]
    public async Task UnreadableRegistry_LogsOneWarningPerKeyAndStillChecksCommonFolders()
    {
        Registry.Fault = new UnauthorizedAccessException("denied");
        var common = AddFolder(DriveC, "GOG Games", "Quasimorph");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo([new DetectedFolder(common, DetectionSource.CommonFolder)]);
        await Assert.That(Warnings).Count().IsEqualTo(2);
    }
}