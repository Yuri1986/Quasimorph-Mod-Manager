using QMM.Core.Import.Exceptions;
using QMM.Core.Import.Models;
using QMM.Tests.Common.Import.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Import.WhenPreparingImport;

/// <summary>
/// Spec "From archive": rejected types, no manifest (acceptance test 24), and staging clean-up.
/// </summary>
public class ForUnusableInput
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly ImportFixture _fixture;

    public ForUnusableInput()
    {
        _fixture = new ImportFixture(_fileSystem, _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-import"));
    }

    [Test]
    [Arguments("Pack.7z", ".7z")]
    [Arguments("Pack.RAR", ".rar")]
    public async Task SevenZipAndRar_AreRejected_WithTheUnpackHint(string fileName, string extension)
    {
        var path = _fixture.WriteArchive(fileName, [1, 2, 3]);

        var exception = await Assert.ThrowsAsync<ModImportException>(() => _fixture.Preparer.PrepareArchiveAsync(path));

        await Assert.That(exception!.Message)
            .IsEqualTo($"{fileName} is a {extension} archive, which QMM can't open. Unpack it and use 'Add folder' instead.");
        await Assert.That(_fixture.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task OtherFileType_IsRejected()
    {
        var path = _fixture.WriteArchive("readme.txt", [1]);

        var exception = await Assert.ThrowsAsync<ModImportException>(() => _fixture.Preparer.PrepareArchiveAsync(path));

        await Assert.That(exception!.Message).IsEqualTo("readme.txt isn't a .zip, .tar.gz or .tgz archive.");
        await Assert.That(exception.Reason).IsEqualTo(ModImportFailure.Other);
    }

    [Test]
    public async Task ZipWithoutManifest_FailsWithTheClearMessage_AndStagingIsDeleted()
    {
        var path = _fixture.WriteArchive("NotAMod.zip", new TestArchive().File("Docs/readme.txt", "hi").ToZip());

        var exception = await Assert.ThrowsAsync<ModImportException>(() => _fixture.Preparer.PrepareArchiveAsync(path));

        await Assert.That(exception!.Message).IsEqualTo("No modmanifest.json found in NotAMod.zip.");
        await Assert.That(exception.Reason).IsEqualTo(ModImportFailure.NoManifest);
        await Assert.That(_fixture.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task DamagedZip_FailsClearly_AndStagingIsDeleted()
    {
        var path = _fixture.WriteArchive("Broken.zip", [0x50, 0x4B, 0x03, 0x04, 0, 0, 0]);

        var exception = await Assert.ThrowsAsync<ModImportException>(() => _fixture.Preparer.PrepareArchiveAsync(path));

        await Assert.That(exception!.Message).StartsWith("Broken.zip is damaged or isn't a valid archive");
        await Assert.That(_fixture.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task MissingFolder_IsRejected()
    {
        var missing = _fileSystem.Path.Combine(_fixture.Root, "nope");

        var exception = await Assert.ThrowsAsync<ModImportException>(() => _fixture.Preparer.PrepareFolderAsync(missing));

        await Assert.That(exception!.Message).IsEqualTo($"{missing} doesn't exist.");
    }
}