using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Library.WhenReadingManifestFile;

public class ForModManifestReader
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly string _folder;

    public ForModManifestReader()
    {
        _folder = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-manifest", "Mod");
        _fileSystem.Directory.CreateDirectory(_folder);
    }

    private ModManifestReader Reader => new(_fileSystem, new CaseInsensitiveFileFinder(_fileSystem), new ModManifestParser());

    [Test]
    public async Task AFolderWithoutManifest_IsNotFound()
    {
        var result = await Reader.ReadAsync(_folder);

        await Assert.That(result.Found).IsFalse();
        await Assert.That(result.Manifest).IsNull();
        await Assert.That(Reader.Find(_folder)).IsNull();
    }

    [Test]
    public async Task AManifestInOtherCase_IsFoundAndParsed()
    {
        var path = _fileSystem.Path.Combine(_folder, "ModManifest.json");
        _fileSystem.File.WriteAllText(path, """{ "UniqueModName": "CaseMod" }""");

        var result = await Reader.ReadAsync(_folder);

        // A file system that ignores case finds the file under the name asked for.
        await Assert.That(result.Path).IsEqualTo(path, StringComparison.OrdinalIgnoreCase);
        await Assert.That(result.ReadError).IsNull();
        await Assert.That(result.Manifest!.Status).IsEqualTo(ManifestStatus.Valid);
        await Assert.That(result.Manifest.Manifest!.UniqueModName).IsEqualTo("CaseMod");
    }

    [Test]
    public async Task AManifestStartingWithAUtf8ByteOrderMark_IsParsed()
    {
        // Editors on Windows often save JSON with a byte order mark.
        byte[] bom = [0xEF, 0xBB, 0xBF];
        _fileSystem.File.WriteAllBytes(
            _fileSystem.Path.Combine(_folder, "modmanifest.json"),
            [.. bom, .. System.Text.Encoding.UTF8.GetBytes("""{ "UniqueModName": "BomMod" }""")]);

        var result = await Reader.ReadAsync(_folder);

        await Assert.That(result.ReadError).IsNull();
        await Assert.That(result.Manifest!.Status).IsEqualTo(ManifestStatus.Valid);
        await Assert.That(result.Manifest.Manifest!.UniqueModName).IsEqualTo("BomMod");
    }

    [Test]
    public async Task AnInvalidManifest_IsReturnedAsParsed()
    {
        _fileSystem.File.WriteAllText(_fileSystem.Path.Combine(_folder, "modmanifest.json"), "not json");

        var result = await Reader.ReadAsync(_folder);

        await Assert.That(result.ReadError).IsNull();
        await Assert.That(result.Manifest!.Status).IsEqualTo(ManifestStatus.Invalid);
    }

    [Test]
    public async Task AnUnreadableManifest_ReturnsTheError()
    {
        var path = _fileSystem.Path.Combine(_folder, "modmanifest.json");
        _fileSystem.File.WriteAllText(path, "{}");
        _fileSystem.GetFile(path).AllowedFileShare = FileShare.None;

        var result = await Reader.ReadAsync(_folder);

        await Assert.That(result.Path).IsEqualTo(path);
        await Assert.That(result.Manifest).IsNull();
        await Assert.That(result.ReadError).IsTypeOf<IOException>();
    }
}