using QMM.Core.GameDetection.Models;

namespace QMM.Tests.Unit.GameDetection.WhenLocatingGameOnWindows;

public class ForCommonFolders : WindowsLocatorTestBase
{
    [Test]
    public async Task EveryFixedDrive_IsSearched()
    {
        var onC = AddFolder(DriveC, "GOG", "Quasimorph");
        var onD = AddFolder(DriveD, "GOG Games", "Quasimorph");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo(
        [
            new DetectedFolder(onC, DetectionSource.CommonFolder),
            new DetectedFolder(onD, DetectionSource.CommonFolder),
        ]);
    }

    [Test]
    public async Task GogGalaxyGamesFolder_IsSearched()
    {
        var programFilesX86 = AddFolder(DriveC, "Program Files (x86)");
        Environment.WithFolder(System.Environment.SpecialFolder.ProgramFilesX86, programFilesX86);
        var galaxy = AddFolder(programFilesX86, "GOG Galaxy", "Games", "Quasimorph");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo([new DetectedFolder(galaxy, DetectionSource.CommonFolder)]);
    }

    [Test]
    public async Task RegistryCandidate_ComesBeforeCommonFolders()
    {
        var common = AddFolder(DriveC, "GOG Games", "Quasimorph");
        var registered = AddFolder(DriveD, "Games", "Quasimorph");
        Registry.WithValue(Wow64Key, "path", registered);

        var found = await CreateLocator().FindAsync();

        await Assert.That(found.Select(folder => folder.Path)).IsEquivalentTo([registered, common]);
        await Assert.That(found[0].Source).IsEqualTo(DetectionSource.GogRegistry);
    }

    [Test]
    public async Task NoInstall_FindsNothingWithoutWarnings()
    {
        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEmpty();
        await Assert.That(Warnings).IsEmpty();
    }
}