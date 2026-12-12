using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.Settings.Models;
using QMM.Core.Storage.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Models;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Workshop.WhenCreatingWorkshopSource;

public class ForFolderNames
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly FakeSettingsMonitor _settings = new();
    private readonly WorkshopModSourceFactory _factory;
    private readonly string _download;

    public ForFolderNames()
    {
        _factory = new WorkshopModSourceFactory(_fileSystem, new PathContainment(_fileSystem, new FixedAppDataLocation("unused")), new FolderNameSanitizer(), _settings);
        _download = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "steamcmd", "content", "3348894966");
    }

    private static WorkshopItemDetails Details(string title) =>
        new(3348894966, title, new DateTimeOffset(2025, 6, 7, 8, 9, 10, TimeSpan.Zero));

    private static readonly ModManifest Manifest = new("DoubleBackpackSize", [], []);

    [Test]
    public async Task ANewInstall_IsNamedIdAndTitle()
    {
        var source = _factory.Create(3348894966, _download, Details("Double Backpack Size"));

        await Assert.That(source.GetNewFolderName(Manifest)).IsEqualTo("3348894966 Double Backpack Size");
        await Assert.That(source.Title).IsEqualTo("Double Backpack Size");
        await Assert.That(source.TimeUpdated).IsEqualTo(Details("x").TimeUpdated);
        await Assert.That(source.Source).IsEqualTo(new WorkshopModSource(3348894966));
    }

    [Test]
    public async Task TheTitle_IsSanitized_AndCutTo60TextElements()
    {
        var source = _factory.Create(3348894966, _download, Details("Bad: <name>? " + new string('a', 80)));

        var name = source.GetNewFolderName(Manifest);

        await Assert.That(name).StartsWith("3348894966 Bad name a");
        await Assert.That(name.Length).IsEqualTo("3348894966 ".Length + 60);
    }

    [Test]
    public async Task WithoutDetails_OrWithoutTitle_OrWithIdOnlyNaming_TheFolderIsTheId()
    {
        var noDetails = _factory.Create(3348894966, _download, null);
        var noTitle = _factory.Create(3348894966, _download, Details("  ?? "));
        _settings.CurrentValue = new QmmSettings { ModFolderNaming = ModFolderNaming.IdOnly };
        var idOnly = _factory.Create(3348894966, _download, Details("Double Backpack Size"));

        await Assert.That(noDetails.GetNewFolderName(Manifest)).IsEqualTo("3348894966");
        await Assert.That(noDetails.TimeUpdated).IsNull();
        await Assert.That(noTitle.GetNewFolderName(Manifest)).IsEqualTo("3348894966");
        await Assert.That(idOnly.GetNewFolderName(Manifest)).IsEqualTo("3348894966");
    }

    private static ModStateEntry Entry(ModSource source) =>
        new("Folder", "Title", "Mod", source, null, DateTimeOffset.UnixEpoch);

    [Test]
    public async Task ItTracksAndAdoptsByWorkshopId()
    {
        var source = _factory.Create(3348894966, _download, Details("Double Backpack Size"));

        await Assert.That(source.IsSameMod(Entry(new WorkshopModSource(3348894966)))).IsTrue();
        await Assert.That(source.IsSameMod(Entry(new WorkshopModSource(1)))).IsFalse();
        await Assert.That(source.IsSameMod(Entry(new ManualModSource()))).IsFalse();
        await Assert.That(source.IsOwnFolderName("3348894966")).IsTrue();
        await Assert.That(source.IsOwnFolderName("3348894966 Old Title")).IsTrue();
        await Assert.That(source.IsOwnFolderName("33488949660")).IsFalse();
        await Assert.That(source.IsOwnFolderName("x 3348894966")).IsFalse();
        await Assert.That(source.AdoptsByUniqueModName).IsTrue();
        await Assert.That(source.GetNumberedFolderName("3348894966 Double Backpack Size", 2))
            .IsEqualTo("3348894966 Double Backpack Size (2)");
    }

    [Test]
    public async Task CleanUp_DeletesTheDownload_OnlyInsideTheSteamCmdFolder()
    {
        var steamCmd = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "steamcmd");
        var outside = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "elsewhere", "3348894966");
        _fileSystem.Directory.CreateDirectory(_download);
        _fileSystem.Directory.CreateDirectory(outside);
        _settings.CurrentValue = new QmmSettings { SteamCmdFolder = steamCmd };

        await _factory.Create(3348894966, _download, null).CleanUpAsync(CancellationToken.None);
        await _factory.Create(3348894966, outside, null).CleanUpAsync(CancellationToken.None);
        await _factory.Create(3348894966, steamCmd, null).CleanUpAsync(CancellationToken.None);

        await Assert.That(_fileSystem.Directory.Exists(_download)).IsFalse();
        await Assert.That(_fileSystem.Directory.Exists(outside)).IsTrue();
        await Assert.That(_fileSystem.Directory.Exists(steamCmd)).IsTrue();
    }
}