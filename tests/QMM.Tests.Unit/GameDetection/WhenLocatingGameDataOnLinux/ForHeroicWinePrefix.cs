using QMM.Core.GameDetection.Models;
using QMM.Platform.Linux.GameDetection.Services;

namespace QMM.Tests.Unit.GameDetection.WhenLocatingGameDataOnLinux;

// Spec acceptance test 15 (detection part): the Wine-prefix game data folder.
public class ForHeroicWinePrefix : HeroicTestBase
{
    private static readonly string Prefix = Path.Combine(Home, "Games", "Heroic", "Prefixes", "default", "Quasimorph");

    [Test]
    public async Task WinePrefix_IsSearchedUnderEveryUser()
    {
        AddFile(GamesConfigJson(NativeConfig), HeroicFixture.GamesConfig(Prefix));
        AddFolder(Prefix, "drive_c", "users", "Public");
        var data = AddFolder(Prefix, "drive_c", "users", "player", "AppData", "LocalLow", "Magnum Scriptum LTD", "Quasimorph");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo([new DetectedFolder(data, DetectionSource.HeroicWinePrefix)]);
    }

    [Test]
    public async Task ProtonPrefix_IsSearchedUnderPfx()
    {
        AddFile(GamesConfigJson(FlatpakConfig), HeroicFixture.GamesConfig(Prefix));
        var data = AddFolder(
            Prefix, "pfx", "drive_c", "users", "steamuser", "AppData", "LocalLow", "Magnum Scriptum LTD", "Quasimorph");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo([new DetectedFolder(data, DetectionSource.HeroicWinePrefix)]);
    }

    [Test]
    public async Task WinePrefixAtRootOfConfig_IsAccepted()
    {
        var escaped = System.Text.Json.JsonEncodedText.Encode(Prefix);
        AddFile(GamesConfigJson(NativeConfig), $$"""{ "winePrefix": "{{escaped}}" }""");
        var data = AddFolder(Prefix, "drive_c", "users", "player", "AppData", "LocalLow", "Magnum Scriptum LTD", "Quasimorph");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found.Select(folder => folder.Path)).IsEquivalentTo([data]);
    }

    [Test]
    public async Task MalformedConfig_FindsNothingAndLogsOneWarning()
    {
        AddFile(GamesConfigJson(NativeConfig), HeroicFixture.Malformed());

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEmpty();
        await Assert.That(Warnings).Count().IsEqualTo(1);
    }

    [Test]
    public async Task PrefixWithoutGameData_FindsNothing()
    {
        AddFile(GamesConfigJson(NativeConfig), HeroicFixture.GamesConfig(Prefix));
        AddFolder(Prefix, "drive_c", "users", "player");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEmpty();
        await Assert.That(Warnings).IsEmpty();
    }

    private LinuxGameDataLocator CreateLocator() =>
        new(FileSystem, CreateHeroic(), Environment, Logger<LinuxGameDataLocator>());
}