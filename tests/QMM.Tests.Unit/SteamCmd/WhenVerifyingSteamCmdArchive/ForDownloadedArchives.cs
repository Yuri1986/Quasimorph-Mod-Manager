using System.IO.Compression;

using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Services;
using QMM.Tests.Common.SteamCmd.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenVerifyingSteamCmdArchive;

public sealed class ForDownloadedArchives
{
    private readonly FakeFileSystem _fileSystem = new();

    [Test]
    public async Task AWholeTarGzWithTheExecutablePasses()
    {
        var path = Write("steamcmd_linux.tar.gz", new TestArchiveBuilder()
            .File("steamcmd.sh", "#!/bin/bash", executable: true)
            .File("linux32/steamcmd", "ELF", executable: true)
            .ToTarGz());

        await new SteamCmdArchiveVerifier(new SteamCmdArchiveReader(_fileSystem)).VerifyAsync(path, "steamcmd.sh", CancellationToken.None);
    }

    [Test]
    public async Task AZipWithTheExecutableBehindDotSlashPasses()
    {
        var path = Write("steamcmd.zip", new TestArchiveBuilder().File("./steamcmd.exe", "MZ").ToZip());

        await new SteamCmdArchiveVerifier(new SteamCmdArchiveReader(_fileSystem)).VerifyAsync(path, "steamcmd.exe", CancellationToken.None);
    }

    [Test]
    public async Task AnExecutableInASubfolderDoesNotCount()
    {
        var path = Write("steamcmd.zip", new TestArchiveBuilder().File("other/steamcmd.exe", "MZ").ToZip());

        await Assert.That(() => Verify(path, "steamcmd.exe"))
            .Throws<SteamCmdArchiveException>()
            .WithMessage("The SteamCMD archive doesn't contain steamcmd.exe.");
    }

    [Test]
    public async Task ATarGzCutShortIsDamaged()
    {
        var whole = new TestArchiveBuilder()
            .File("steamcmd.sh", "#!/bin/bash", executable: true)
            .File("linux32/steamcmd", new string('x', 20000), executable: true)
            .ToTarGz();
        var path = Write("steamcmd_linux.tar.gz", whole[..(whole.Length / 2)]);

        await Assert.That(() => Verify(path, "steamcmd.sh")).Throws<SteamCmdArchiveException>();
    }

    [Test]
    public async Task AZipCutShortIsDamaged()
    {
        var whole = new TestArchiveBuilder().File("steamcmd.exe", new string('x', 5000)).ToZip();
        var path = Write("steamcmd.zip", whole[..(whole.Length - 30)]);

        await Assert.That(() => Verify(path, "steamcmd.exe")).Throws<SteamCmdArchiveException>();
    }

    [Test]
    public async Task AZipEntryWithAWrongChecksumIsDamaged()
    {
        var path = Write("steamcmd.zip", StoredZipWithFlippedByte());

        await Assert.That(() => Verify(path, "steamcmd.exe"))
            .Throws<SteamCmdArchiveException>()
            .WithMessageContaining("damaged");
    }

    [Test]
    public async Task AnHtmlPageIsDamaged()
    {
        var path = Write("steamcmd_linux.tar.gz", "<html>Sign in to the Wi-Fi</html>"u8.ToArray());

        await Assert.That(() => Verify(path, "steamcmd.sh"))
            .Throws<SteamCmdArchiveException>()
            .WithMessageContaining("damaged");
    }

    [Test]
    public async Task AnUnknownExtensionIsRefused()
    {
        var path = Write("steamcmd.7z", [1, 2, 3]);

        await Assert.That(() => Verify(path, "steamcmd.exe"))
            .Throws<SteamCmdArchiveException>()
            .WithMessage("steamcmd.7z isn't a .zip or .tar.gz archive.");
    }

    private Task Verify(string path, string executable) =>
        new SteamCmdArchiveVerifier(new SteamCmdArchiveReader(_fileSystem)).VerifyAsync(path, executable, CancellationToken.None);

    private string Write(string name, byte[] content)
    {
        var folder = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-verify");
        _fileSystem.Directory.CreateDirectory(folder);
        var path = _fileSystem.Path.Combine(folder, name);
        _fileSystem.File.WriteAllBytes(path, content);
        return path;
    }

    /// <summary>
    /// A zip whose only entry is stored uncompressed, with one content byte changed after the CRC was written, so
    /// only the CRC check can notice.
    /// </summary>
    private static byte[] StoredZipWithFlippedByte()
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = archive.CreateEntry("steamcmd.exe", CompressionLevel.NoCompression);
            using var stream = entry.Open();
            stream.Write("MZ-steamcmd-content"u8);
        }

        var bytes = buffer.ToArray();
        var at = bytes.AsSpan().IndexOf("MZ-steamcmd-content"u8);
        bytes[at + 3] ^= 0xFF;
        return bytes;
    }
}