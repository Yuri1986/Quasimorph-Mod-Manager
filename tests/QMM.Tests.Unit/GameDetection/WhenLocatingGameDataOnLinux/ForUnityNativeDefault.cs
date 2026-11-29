using QMM.Core.GameDetection.Models;
using QMM.Platform.Linux.GameDetection.Services;

namespace QMM.Tests.Unit.GameDetection.WhenLocatingGameDataOnLinux;

public class ForUnityNativeDefault : HeroicTestBase
{
    [Test]
    public async Task DotConfigUnity3d_IsFound()
    {
        var data = AddFolder(Home, ".config", "unity3d", "Magnum Scriptum LTD", "Quasimorph");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo([new DetectedFolder(data, DetectionSource.UnityNativeDefault)]);
    }

    [Test]
    public async Task XdgConfigHome_ReplacesDotConfig()
    {
        var configHome = AddFolder(Home, "custom-config");
        Environment.WithVariable("XDG_CONFIG_HOME", configHome);
        var data = AddFolder(configHome, "unity3d", "Magnum Scriptum LTD", "Quasimorph");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found.Select(folder => folder.Path)).IsEquivalentTo([data]);
    }

    [Test]
    public async Task RelativeXdgConfigHome_IsIgnored()
    {
        Environment.WithVariable("XDG_CONFIG_HOME", "relative-config");
        var data = AddFolder(Home, ".config", "unity3d", "Magnum Scriptum LTD", "Quasimorph");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found.Select(folder => folder.Path)).IsEquivalentTo([data]);
    }

    [Test]
    public async Task WinePrefixCandidate_ComesFirst()
    {
        var prefix = Path.Combine(Home, "prefix");
        AddFile(GamesConfigJson(NativeConfig), HeroicFixture.GamesConfig(prefix));
        var wine = AddFolder(prefix, "drive_c", "users", "player", "AppData", "LocalLow", "Magnum Scriptum LTD", "Quasimorph");
        var native = AddFolder(Home, ".config", "unity3d", "Magnum Scriptum LTD", "Quasimorph");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found.Select(folder => folder.Path)).IsEquivalentTo([wine, native]);
    }

    private LinuxGameDataLocator CreateLocator() =>
        new(FileSystem, CreateHeroic(), Environment, Logger<LinuxGameDataLocator>());
}