using QMM.Core.Archives.Models;
using QMM.Core.Import.Exceptions;
using QMM.Tests.Common.Import.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Import.WhenPreparingImport;

public class ForArchivesAndFolders
{
    private readonly FakeFileSystem _fileSystem = new();

    private string Root => _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-import");

    private string WriteFolderMod(string name, string uniqueModName)
    {
        var folder = _fileSystem.Path.Combine(Root, "unpacked", name);
        _fileSystem.Directory.CreateDirectory(folder);
        _fileSystem.File.WriteAllText(_fileSystem.Path.Combine(folder, "modmanifest.json"), $$"""{ "UniqueModName": "{{uniqueModName}}" }""");
        _fileSystem.File.WriteAllText(_fileSystem.Path.Combine(folder, "Mod.dll"), "dll");
        return folder;
    }

    [Test]
    public async Task Zip_RecordsFileNameHashAndTime_AndFindsTheMods()
    {
        var fixture = new ImportFixture(_fileSystem, Root);
        var bytes = new TestArchive().Mod("ModA", "ModA").Mod("ModB", "ModB").ToZip();
        var path = fixture.WriteArchive("Pack.zip", bytes);

        var package = await fixture.Preparer.PrepareArchiveAsync(path);

        await Assert.That(package.Name).IsEqualTo("Pack.zip");
        await Assert.That(package.Source.FileName).IsEqualTo("Pack.zip");
        await Assert.That(package.Source.Sha256).IsEqualTo(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(bytes)));
        await Assert.That(package.Source.ImportedAt).IsEqualTo(FakeClock.DefaultStart);
        await Assert.That(package.Roots.Select(root => root.UniqueModName!)).IsEquivalentTo(["ModA", "ModB"]);
        await Assert.That(package.StagingFolder).StartsWith(fixture.StagingFolder);
    }

    [Test]
    public async Task Folder_IsCopiedNotMoved()
    {
        var fixture = new ImportFixture(_fileSystem, Root);
        var source = WriteFolderMod("ShowHunger", "NBKRedSpy_ShowHunger");

        var package = await fixture.Preparer.PrepareFolderAsync(source);

        await Assert.That(_fileSystem.File.Exists(_fileSystem.Path.Combine(source, "Mod.dll"))).IsTrue();
        await Assert.That(package.Roots.Single().RelativePath).IsEqualTo("ShowHunger");
        await Assert.That(package.Roots.Single().Path).StartsWith(package.StagingFolder);
        await Assert.That(package.Source.FileName).IsEqualTo("ShowHunger");
        await Assert.That(package.Source.Sha256).IsNull();
    }

    [Test]
    public async Task FolderOverTheEntryCap_IsRejected_AndStagingIsDeleted()
    {
        var fixture = new ImportFixture(_fileSystem, Root, new ArchiveLimits(1024 * 1024, 1));
        var source = WriteFolderMod("Big", "Big");

        var exception = await Assert.ThrowsAsync<ModImportException>(() => fixture.Preparer.PrepareFolderAsync(source));

        await Assert.That(exception!.Message).IsEqualTo("Big holds more than 1 files and folders, so it wasn't imported.");
        await Assert.That(fixture.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task FolderOverTheSizeCap_IsRejected()
    {
        var fixture = new ImportFixture(_fileSystem, Root, new ArchiveLimits(10, 100));
        var source = WriteFolderMod("Big", "Big");

        var exception = await Assert.ThrowsAsync<ModImportException>(() => fixture.Preparer.PrepareFolderAsync(source));

        await Assert.That(exception!.Message).IsEqualTo("Big is larger than 10 bytes, so it wasn't imported.");
    }

    [Test]
    public async Task FolderHoldingTheStagingFolder_IsRejected()
    {
        var fixture = new ImportFixture(_fileSystem, Root);
        _fileSystem.Directory.CreateDirectory(fixture.StagingFolder);

        var exception = await Assert.ThrowsAsync<ModImportException>(() => fixture.Preparer.PrepareFolderAsync(Root));

        await Assert.That(exception!.Message).EndsWith("holds QMM's own staging folder, so it can't be imported.");
        await Assert.That(fixture.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task FolderHoldingTheStagingFolder_InAnotherCase_IsRejectedWhereTheOsIgnoresCase()
    {
        // As on Windows: the same folder, spelled in capitals.
        var fixture = new ImportFixture(_fileSystem, Root, pathComparison: StringComparison.OrdinalIgnoreCase);
        _fileSystem.Directory.CreateDirectory(fixture.StagingFolder);
        var differentlyCased = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "QMM-IMPORT");
        _fileSystem.Directory.CreateDirectory(differentlyCased);

        var exception = await Assert.ThrowsAsync<ModImportException>(() => fixture.Preparer.PrepareFolderAsync(differentlyCased));

        await Assert.That(exception!.Message).EndsWith("holds QMM's own staging folder, so it can't be imported.");
    }
}