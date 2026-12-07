using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.Core.AppData.Abstractions;
using QMM.Core.ModLists.Models;
using QMM.Core.ModLists.Services;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.ModLists.WhenStoringModLists;

/// <summary>
/// Spec "Mod lists": <c>&lt;AppData&gt;/modlists.json</c> keeps the lists and the current one; a missing file means
/// no lists, and a file that can't be used means no lists with the problem.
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
        new(new JsonFileStore<ModListsDocument>(_fileSystem, new FakeClock(), new AtomicFileWriter(_fileSystem), new FreePathFinder(_fileSystem), [], NullLogger<JsonFileStore<ModListsDocument>>.Instance), _paths, NullLogger<ModListStore>.Instance);

    [Test]
    public async Task WithoutAFile_ThereAreNoLists()
    {
        var result = await Store().LoadAsync();

        await Assert.That(result.Status).IsEqualTo(ModListsLoadStatus.Missing);
        await Assert.That(result.Problem).IsNull();
        await Assert.That(result.Document.Current).IsNull();
        await Assert.That(result.Document.Lists).IsEmpty();
    }

    [Test]
    public async Task SavedLists_LoadBack()
    {
        var saved = new ModListsDocument("Minimal", [new ModList("Default", [new("A", WorkshopId: 1)]), new ModList("Minimal", [])]);

        await Store().SaveAsync(saved);
        var result = await Store().LoadAsync();
        var loaded = result.Document;

        await Assert.That(result.Status).IsEqualTo(ModListsLoadStatus.Loaded);
        await Assert.That(loaded.Current).IsEqualTo("Minimal");
        await Assert.That(loaded.Lists.Select(list => list.Name)).IsEquivalentTo(["Default", "Minimal"]);
        await Assert.That(loaded.Lists[0].Mods.Single()).IsEqualTo(new ModListEntry("A", WorkshopId: 1));
    }

    [Test]
    public async Task ACorruptFile_IsMovedAside_AndMeansNoLists_WithTheProblem()
    {
        WriteFile("{ broken");

        var result = await Store().LoadAsync();

        await Assert.That(result.Status).IsEqualTo(ModListsLoadStatus.Corrupt);
        await Assert.That(result.Document.Lists).IsEmpty();
        await Assert.That(result.Problem).Contains("moved to");
        await Assert.That(_fileSystem.File.Exists(_file)).IsFalse();
    }

    [Test]
    public async Task AFileFromANewerQmm_IsLeftAlone_AndMeansNoLists_WithTheProblem()
    {
        const string json = """{ "schemaVersion": 99, "lists": [] }""";
        WriteFile(json);

        var result = await Store().LoadAsync();

        await Assert.That(result.Status).IsEqualTo(ModListsLoadStatus.TooNew);
        await Assert.That(result.Document.Lists).IsEmpty();
        await Assert.That(result.Problem).Contains("aren't saved");
        await Assert.That(_fileSystem.File.ReadAllText(_file)).IsEqualTo(json);
    }

    [Test]
    public async Task AFileThatCantBeRead_MeansNoLists_WithTheProblem()
    {
        var store = Substitute.For<IJsonFileStore<ModListsDocument>>();
        store.LoadAsync(_file, Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("The file is locked."));

        var result = await new ModListStore(store, _paths, NullLogger<ModListStore>.Instance).LoadAsync();

        await Assert.That(result.Status).IsEqualTo(ModListsLoadStatus.Unreadable);
        await Assert.That(result.Document.Lists).IsEmpty();
        await Assert.That(result.Problem).Contains("The file is locked.");
    }

    private void WriteFile(string json)
    {
        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.GetDirectoryName(_file)!);
        _fileSystem.File.WriteAllText(_file, json);
    }
}