using QMM.Core.GameDetection.Models;
using QMM.Platform.Linux.GameDetection.Services;

namespace QMM.Tests.Unit.GameDetection.WhenLocatingGameOnLinux;

// Spec acceptance test 15 (detection part), on fixtures checked against ludusavi's Heroic reader (F25).
public class ForHeroicLibrary : HeroicTestBase
{
    [Test]
    public async Task NativeHeroic_FindsTheQuasimorphEntryOnly()
    {
        var install = AddFolder(Home, "Games", "Heroic", "Quasimorph");
        var other = AddFolder(Home, "Games", "Heroic", "OtherGame");
        AddFile(InstalledJson(NativeConfig), HeroicFixture.Installed(install, other));

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo([new DetectedFolder(install, DetectionSource.HeroicLibrary)]);
    }

    [Test]
    public async Task FlatpakHeroic_IsRead()
    {
        var install = AddFolder(Home, "Heroic Games", "Quasimorph");
        AddFile(InstalledJson(FlatpakConfig), HeroicFixture.InstalledArray(install));

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo([new DetectedFolder(install, DetectionSource.HeroicLibrary)]);
    }

    [Test]
    public async Task XdgConfigHome_ReplacesDotConfig()
    {
        var configHome = AddFolder(Home, "custom-config");
        Environment.WithVariable("XDG_CONFIG_HOME", configHome);
        var install = AddFolder(Home, "Elsewhere", "Quasimorph");
        AddFile(InstalledJson(Path.Combine(configHome, "heroic")), HeroicFixture.InstalledArray(install));

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo([new DetectedFolder(install, DetectionSource.HeroicLibrary)]);
    }

    [Test]
    public async Task HeroicInstallInDefaultFolder_IsListedOnceAsHeroic()
    {
        var install = AddFolder(Home, "Games", "Heroic", "Quasimorph");
        AddFile(InstalledJson(NativeConfig), HeroicFixture.InstalledArray(install));

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEquivalentTo([new DetectedFolder(install, DetectionSource.HeroicLibrary)]);
    }

    private LinuxGameLocator CreateLocator() =>
        new(FileSystem, CreateHeroic(), Environment, Logger<LinuxGameLocator>());
}