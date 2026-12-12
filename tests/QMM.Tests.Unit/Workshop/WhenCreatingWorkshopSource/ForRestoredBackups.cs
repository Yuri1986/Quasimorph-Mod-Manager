using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.Storage.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Workshop.WhenCreatingWorkshopSource;

public class ForRestoredBackups
{
    private static readonly ModManifest Manifest = new("DoubleBackpackSize", [], []);
    private static readonly DateTimeOffset Baseline = new(2025, 6, 7, 8, 9, 10, TimeSpan.Zero);

    private readonly FakeFileSystem _fileSystem = new();
    private readonly WorkshopModSourceFactory _factory;
    private readonly string _staged;

    public ForRestoredBackups()
    {
        _factory = new WorkshopModSourceFactory(_fileSystem, new PathContainment(_fileSystem, new FixedAppDataLocation("unused")), new FolderNameSanitizer(), new FakeSettingsMonitor());
        _staged = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "staging", "1", "Mod");
    }

    [Test]
    public async Task TheRecordedItemPinTitleAndBaseline_AreKept_AndANewInstallTakesTheRecordedFolderName()
    {
        var source = _factory.Restore(new WorkshopModSource(3348894966, Pinned: true), _staged, "Double Backpack Size", Baseline, "3348894966 Double Backpack Size");

        await Assert.That(source.Source).IsEqualTo(new WorkshopModSource(3348894966, Pinned: true));
        await Assert.That(source.SourceFolder).IsEqualTo(_staged);
        await Assert.That(source.Title).IsEqualTo("Double Backpack Size");
        await Assert.That(source.TimeUpdated).IsEqualTo(Baseline);
        await Assert.That(source.GetNewFolderName(Manifest)).IsEqualTo("3348894966 Double Backpack Size");
    }

    [Test]
    public async Task TheRecordedFolderName_IsSanitized_OrTheIdWhenNothingIsLeft()
    {
        await Assert.That(_factory.Restore(new WorkshopModSource(1), _staged, "", null, "Bad: <name>?").GetNewFolderName(Manifest)).IsEqualTo("Bad name");
        await Assert.That(_factory.Restore(new WorkshopModSource(1), _staged, "", null, "<>?").GetNewFolderName(Manifest)).IsEqualTo("1");
    }
}