using System.IO.Hashing;
using System.Text;

using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Models;
using QMM.Core.SteamCmd.Services;
using QMM.Tests.Common.SteamCmd.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenReadingSteamCmdArchive;

public sealed class ForSupportedArchives
{
    private const UnixFileMode AnyExecute = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    private readonly FakeFileSystem _fileSystem = new();

    [Test]
    public async Task ATarGz_YieldsFilesFoldersAndLinks_WithModesAndContent()
    {
        var path = Write("steamcmd_linux.tgz", new TestArchiveBuilder()
            .File("linux32/")
            .File("steamcmd.sh", "#!/bin/bash", executable: true)
            .File("readme.txt", "hello")
            .SymbolicLink("linux32/link", "../steamcmd.sh")
            .ToTarGz());

        var entries = await ReadAllAsync(path);

        await Assert.That(entries.Select(entry => (entry.Name, entry.Kind))).IsEquivalentTo(
        [
            ("linux32/", SteamCmdArchiveEntryKind.Directory),
            ("steamcmd.sh", SteamCmdArchiveEntryKind.File),
            ("readme.txt", SteamCmdArchiveEntryKind.File),
            ("linux32/link", SteamCmdArchiveEntryKind.SymbolicLink),
        ]);
        await Assert.That(entries[1].Mode & AnyExecute).IsNotEqualTo((UnixFileMode)0);
        await Assert.That(entries[2].Mode & AnyExecute).IsEqualTo((UnixFileMode)0);
        await Assert.That(entries[1].Content).IsEqualTo("#!/bin/bash");
        await Assert.That(entries[3].LinkName).IsEqualTo("../steamcmd.sh");
        await Assert.That(entries.All(entry => entry.Crc32 is null)).IsTrue();
    }

    [Test]
    public async Task AZip_YieldsFilesWithTheirChecksum_AndFoldersWithoutContent()
    {
        var path = Write("steamcmd.zip", new TestArchiveBuilder()
            .File("sub/")
            .File("steamcmd.exe", "MZ", executable: true)
            .ToZip());

        var entries = await ReadAllAsync(path);

        await Assert.That(entries.Select(entry => (entry.Name, entry.Kind))).IsEquivalentTo(
        [
            ("sub/", SteamCmdArchiveEntryKind.Directory),
            ("steamcmd.exe", SteamCmdArchiveEntryKind.File),
        ]);
        await Assert.That(entries[0].Crc32).IsNull();
        await Assert.That(entries[0].Content).IsNull();
        await Assert.That(entries[1].Content).IsEqualTo("MZ");
        await Assert.That(entries[1].Crc32).IsEqualTo(Crc32.HashToUInt32("MZ"u8));
        await Assert.That(entries[1].Mode & AnyExecute).IsNotEqualTo((UnixFileMode)0);
    }

    [Test]
    public async Task AnUnknownExtension_IsRefusedOnTheFirstStep()
    {
        var path = Write("steamcmd.7z", [1, 2, 3]);

        await Assert.That(() => ReadAllAsync(path))
            .Throws<SteamCmdArchiveException>()
            .WithMessage("steamcmd.7z isn't a .zip or .tar.gz archive.");
    }

    [Test]
    public async Task Damage_IsReportedAsADamagedArchive()
    {
        var path = Write("steamcmd_linux.tar.gz", "<html>Sign in</html>"u8.ToArray());

        var exception = await Assert.ThrowsAsync<SteamCmdArchiveException>(() => ReadAllAsync(path));

        await Assert.That(exception!.Message).StartsWith("The SteamCMD archive is damaged: ");
        await Assert.That(exception.InnerException).IsTypeOf<InvalidDataException>();
    }

    private async Task<List<ReadEntry>> ReadAllAsync(string path)
    {
        var entries = new List<ReadEntry>();
        await foreach (var entry in new SteamCmdArchiveReader(_fileSystem).ReadAsync(path, CancellationToken.None))
        {
            string? content = null;
            await entry.ReadContentAsync(async stream =>
            {
                using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
                content = await reader.ReadToEndAsync();
            });
            entries.Add(new ReadEntry(entry.Name, entry.Kind, entry.Mode, entry.LinkName, entry.Crc32, content));
        }

        return entries;
    }

    private string Write(string name, byte[] content)
    {
        var folder = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-read");
        _fileSystem.Directory.CreateDirectory(folder);
        var path = _fileSystem.Path.Combine(folder, name);
        _fileSystem.File.WriteAllBytes(path, content);
        return path;
    }

    private sealed record ReadEntry(
        string Name,
        SteamCmdArchiveEntryKind Kind,
        UnixFileMode Mode,
        string LinkName,
        uint? Crc32,
        string? Content);
}