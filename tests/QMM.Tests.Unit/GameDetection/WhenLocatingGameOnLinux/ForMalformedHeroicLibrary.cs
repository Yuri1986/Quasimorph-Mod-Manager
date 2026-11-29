using QMM.Platform.Linux.GameDetection.Services;

namespace QMM.Tests.Unit.GameDetection.WhenLocatingGameOnLinux;

public class ForMalformedHeroicLibrary : HeroicTestBase
{
    [Test]
    public async Task FindsNothingAndLogsOneWarning()
    {
        AddFile(InstalledJson(NativeConfig), HeroicFixture.Malformed());

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEmpty();
        await Assert.That(Warnings).Count().IsEqualTo(1);
    }

    [Test]
    public async Task CommonFoldersAreStillChecked()
    {
        AddFile(InstalledJson(NativeConfig), HeroicFixture.Malformed());
        var common = AddFolder(Home, "GOG Games", "Quasimorph");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found.Select(folder => folder.Path)).IsEquivalentTo([common]);
    }

    [Test]
    public async Task UnexpectedShape_FindsNothingWithoutThrowing()
    {
        AddFile(InstalledJson(NativeConfig), """{ "installed": { "appName": "1429058266" } }""");

        var found = await CreateLocator().FindAsync();

        await Assert.That(found).IsEmpty();
    }

    private LinuxGameLocator CreateLocator() =>
        new(FileSystem, CreateHeroic(), Environment, Logger<LinuxGameLocator>());
}