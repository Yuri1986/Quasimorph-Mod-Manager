using QMM.Core.GitHub.Services;
using QMM.Core.ModLists.Exceptions;
using QMM.Core.ModLists.Models;
using QMM.Core.ModLists.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.ModLists.WhenExportingAndImporting;

/// <summary>
/// Spec "Mod lists": Export writes a JSON file that Import reads back; anything else is refused with a reason and
/// left untouched.
/// </summary>
public class ForModListFile
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly string _path;

    public ForModListFile()
    {
        var folder = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-lists");
        _fileSystem.Directory.CreateDirectory(folder);
        _path = _fileSystem.Path.Combine(folder, "list.json");
    }

    private ModListFiles Files() => new(_fileSystem, new AtomicFileWriter(_fileSystem), new GitHubUrls());

    private void Write(string json) => _fileSystem.File.WriteAllText(_path, json);

    [Test]
    public async Task AnExportedList_ImportsUnchanged()
    {
        var list = new ModList("Testing", [new("A", "Mod A", WorkshopId: 42), new("B", GitHubRepository: "owner/repo"), new("C")]);

        await Files().ExportAsync(_path, list);
        var imported = await Files().ImportAsync(_path);

        await Assert.That(imported.Name).IsEqualTo("Testing");
        await Assert.That(imported.Mods).IsEquivalentTo(list.Mods, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        var text = await _fileSystem.File.ReadAllTextAsync(_path);
        await Assert.That(text).Contains("\"format\": \"qmm-mod-list\"");
        await Assert.That(text).DoesNotContain("null");
    }

    [Test]
    [Arguments("not json", "isn't valid JSON")]
    [Arguments("{\"format\":\"something-else\",\"version\":1,\"name\":\"A\",\"mods\":[]}", "isn't a QMM mod list")]
    [Arguments("{\"format\":\"qmm-mod-list\",\"version\":2,\"name\":\"A\",\"mods\":[]}", "newer QMM")]
    [Arguments("{\"format\":\"qmm-mod-list\",\"version\":1,\"name\":\" \",\"mods\":[]}", "no list name")]
    [Arguments("{\"format\":\"qmm-mod-list\",\"version\":0,\"name\":\"A\",\"mods\":[]}", "version isn't valid")]
    [Arguments("{\"format\":\"qmm-mod-list\",\"version\":-1,\"name\":\"A\",\"mods\":[]}", "version isn't valid")]
    [Arguments("{\"format\":\"qmm-mod-list\",\"name\":\"A\",\"mods\":[]}", "version isn't valid")]
    public async Task AFileThatIsntAList_IsRefused_AndLeftAlone(string json, string reason)
    {
        Write(json);

        var exception = await Assert.That(() => Files().ImportAsync(_path)).Throws<ModListFileException>();

        await Assert.That(exception!.Message).Contains(reason);
        await Assert.That(await _fileSystem.File.ReadAllTextAsync(_path)).IsEqualTo(json);
    }

    [Test]
    public async Task AFailedExport_LeavesTheOldFileWhole_AndNoTemporaryFile()
    {
        Write("old content");
        _fileSystem.MoveFault = (_, destination) => destination == _path ? new IOException("Disk full") : null;

        var exception = await Assert.That(() => Files().ExportAsync(_path, new ModList("Testing", [new("A")])))
            .Throws<ModListFileException>();

        await Assert.That(exception!.Message).Contains("Disk full");
        await Assert.That(await _fileSystem.File.ReadAllTextAsync(_path)).IsEqualTo("old content");
        await Assert.That(_fileSystem.Directory.GetFiles(_fileSystem.Path.GetDirectoryName(_path)!)).IsEquivalentTo([_path]);
    }

    [Test]
    public async Task AMissingFile_IsRefused()
    {
        await Assert.That(() => Files().ImportAsync(_path + ".missing")).Throws<ModListFileException>();
    }

    [Test]
    public async Task ImportedEntries_AreCleaned()
    {
        Write("""
            {"format":"qmm-mod-list","version":1,"name":" Shared ","mods":[
              {"uniqueModName":" A ","title":" ","gitHubRepository":"https://evil.example/x"},
              {"uniqueModName":"A","workshopId":1},
              {"uniqueModName":""},
              {"uniqueModName":"B","gitHubRepository":"owner/repo.name"}
            ]}
            """);

        var list = await Files().ImportAsync(_path);

        await Assert.That(list.Name).IsEqualTo("Shared");
        await Assert.That(list.Mods).IsEquivalentTo(
            [new ModListEntry("A"), new ModListEntry("B", GitHubRepository: "owner/repo.name")],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("-owner/repo")]
    [Arguments("owner/.")]
    [Arguments("owner/..")]
    [Arguments("owner/repo/extra")]
    [Arguments("own%2Fer/repo")]
    [Arguments("ownerwithfortyletters0000000000000000000/repo")]
    public async Task ARepositoryGitHubWouldRefuse_IsDropped(string repository)
    {
        // CL-D1: the import asks the one home of the owner/repo grammar (IGitHubUrls), so its rules hold here too.
        Write($$"""
            {"format":"qmm-mod-list","version":1,"name":"Shared","mods":[
              {"uniqueModName":"A","gitHubRepository":"{{repository}}"}
            ]}
            """);

        var list = await Files().ImportAsync(_path);

        await Assert.That(list.Mods.Single().GitHubRepository).IsNull();
    }
}