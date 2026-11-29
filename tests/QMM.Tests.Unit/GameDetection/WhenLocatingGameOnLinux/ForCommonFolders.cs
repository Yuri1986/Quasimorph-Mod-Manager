using QMM.Core.GameDetection.Models;
using QMM.Platform.Linux.GameDetection.Services;

namespace QMM.Tests.Unit.GameDetection.WhenLocatingGameOnLinux;

public class ForCommonFolders : HeroicTestBase
{
    [Test]
    public async Task HeroicAndGogGamesFolders_AreFoundWithoutHeroicConfig()
    {
        var heroic = AddFolder(Home, "Games", "Heroic", "Quasimorph");
        var gog = AddFolder(Home, "GOG Games", "Quasimorph");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo(
        [
            new DetectedFolder(heroic, DetectionSource.CommonFolder),
            new DetectedFolder(gog, DetectionSource.CommonFolder),
        ]);
        await Assert.That(Warnings).IsEmpty();
    }

    [Test]
    public async Task NoInstall_FindsNothing()
    {
        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEmpty();
    }

    private LinuxGameLocator CreateLocator() =>
        new(FileSystem, CreateHeroic(), Environment, Logger<LinuxGameLocator>());
}