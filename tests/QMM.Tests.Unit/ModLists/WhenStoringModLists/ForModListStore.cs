using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.AppData.Abstractions;
using QMM.Core.ModLists.Models;
using QMM.Core.ModLists.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.ModLists.WhenStoringModLists;

/// <summary>
/// Spec "Mod lists": <c>&lt;AppData&gt;/modlists.json</c> keeps the lists and the current one; a missing or corrupt
/// file means no lists.
/// </summary>
public class ForModListStore
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly IAppDataPaths _paths = Substitute.For<IAppDataPaths>();
    private readonly string _file;

    public ForModListStore()
    {
        _file = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-lists", "app-data", "modlists.json");
        _paths.ModListsFile.Returns(_file);
    }

    private ModListStore Store() =>
        new(new JsonFileStore<ModListsDocument>(_fileSystem, new FakeClock(), new AtomicFileWriter(_fileSystem), new FreePathFinder(_fileSystem), []), _paths, NullLogger<ModListStore>.Instance);

    [Test]
    public async Task WithoutAFile_ThereAreNoLists()
    {
        var document = await Store().LoadAsync();

        await Assert.That(document.Current).IsNull();
        await Assert.That(document.Lists).IsEmpty();
    }

    [Test]
    public async Task SavedLists_LoadBack()
    {
        var saved = new ModListsDocument("Minimal", [new ModList("Default", [new("A", WorkshopId: 1)]), new ModList("Minimal", [])]);

        await Store().SaveAsync(saved);
        var loaded = await Store().LoadAsync();

        await Assert.That(loaded.Current).IsEqualTo("Minimal");
        await Assert.That(loaded.Lists.Select(list => list.Name)).IsEquivalentTo(["Default", "Minimal"]);
        await Assert.That(loaded.Lists[0].Mods.Single()).IsEqualTo(new ModListEntry("A", WorkshopId: 1));
    }

    [Test]
    public async Task ACorruptFile_IsMovedAside_AndMeansNoLists()
    {
        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.GetDirectoryName(_file)!);
        await _fileSystem.File.WriteAllTextAsync(_file, "{ broken");

        var document = await Store().LoadAsync();

        await Assert.That(document.Lists).IsEmpty();
        await Assert.That(_fileSystem.File.Exists(_file)).IsFalse();
    }
}