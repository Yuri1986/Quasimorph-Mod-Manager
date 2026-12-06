using QMM.Core.GameDetection.Models;

namespace QMM.Tests.Unit.GameDetection.WhenLocatingGameOnLinux;

public class ForUnreadableHeroicLibrary : HeroicTestBase
{
    [Test]
    public async Task ALockedNativeFile_IsSkipped_AndTheFlatpakOneIsStillRead()
    {
        var install = AddFolder(Home, "Heroic Games", "Quasimorph");
        AddFile(InstalledJson(NativeConfig), HeroicFixture.InstalledArray(AddFolder(Home, "Native", "Quasimorph")));
        FileSystem.GetFile(InstalledJson(NativeConfig)).AllowedFileShare = FileShare.None;
        AddFile(InstalledJson(FlatpakConfig), HeroicFixture.InstalledArray(install));

        var found = await CreateHeroic().GetInstallPathsAsync();

        await Assert.That(found).IsEquivalentTo([install]);
        await Assert.That(Warnings).Count().IsEqualTo(1);
    }

    [Test]
    public async Task ALockedGamesConfig_IsSkipped_AndTheFlatpakPrefixIsStillRead()
    {
        var prefix = Path.Combine(Home, "Prefixes", "Quasimorph");
        AddFile(GamesConfigJson(NativeConfig), HeroicFixture.GamesConfig(Path.Combine(Home, "Other")));
        FileSystem.GetFile(GamesConfigJson(NativeConfig)).AllowedFileShare = FileShare.None;
        AddFile(GamesConfigJson(FlatpakConfig), HeroicFixture.GamesConfig(prefix));

        var found = await CreateHeroic().GetWinePrefixesAsync();

        await Assert.That(found).IsEquivalentTo([prefix]);
        await Assert.That(Warnings).Count().IsEqualTo(1);
    }
}