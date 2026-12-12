using System.IO.Compression;
using System.Text;

using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Import.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenExtractingSteamCmdArchive;

public sealed class ForUnsafeOrUnknownArchives
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly string _root;

    public ForUnsafeOrUnknownArchives()
    {
        _root = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-extract");
        _fileSystem.Directory.CreateDirectory(_root);
    }

    [Test]
    [Arguments("../evil.sh")]
    [Arguments("linux32/../../evil.sh")]
    public async Task AnEntryLeavingTheFolderIsRefused(string name)
    {
        var archive = Write("steamcmd.tar.gz", new TestArchive().File(name, "x").ToTarGz());

        await Assert.That(() => Extract(archive)).Throws<SteamCmdArchiveException>();
        await Assert.That(_fileSystem.File.Exists(_fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "evil.sh"))).IsFalse();
    }

    [Test]
    public async Task AZipEntryLeavingTheFolderIsRefused()
    {
        var archive = Write("steamcmd.zip", new TestArchive().File("../evil.exe", "x").ToZip());

        await Assert.That(() => Extract(archive)).Throws<SteamCmdArchiveException>();
    }

    [Test]
    public async Task ASymbolicLinkPointingOutsideIsRefused()
    {
        var archive = Write("steamcmd.tar.gz", new TestArchive().Link("link", "../../etc/passwd").ToTarGz());

        await Assert.That(() => Extract(archive)).Throws<SteamCmdArchiveException>();
    }

    [Test]
    public async Task ASymbolicLinkWithAnEmptyTargetIsRefused()
    {
        // CS-A1: an empty link name used to fail with an ArgumentOutOfRangeException instead of the archive's own error.
        // TarWriter refuses an empty link name, so the header is written by hand.
        var archive = Write("steamcmd.tar.gz", TarGzWithEmptySymbolicLink("link"));

        await Assert.That(() => Extract(archive)).Throws<SteamCmdArchiveException>();
    }

    [Test]
    public async Task AZipReportsItsUnixExecutables()
    {
        var archive = Write(
            "steamcmd.zip",
            new TestArchive().File("steamcmd.exe", "MZ").ExecutableFile("tool.sh", "#!").ToZip());
        var destination = _fileSystem.Path.Combine(_root, "out");

        var executables = await new SteamCmdArchiveExtractor(_fileSystem, new SteamCmdArchiveReader(_fileSystem), new PathContainment(_fileSystem, new FixedAppDataLocation("unused")))
            .ExtractAsync(archive, destination, CancellationToken.None);

        await Assert.That(_fileSystem.File.ReadAllText(_fileSystem.Path.Combine(destination, "steamcmd.exe"))).IsEqualTo("MZ");
        await Assert.That(executables).IsEquivalentTo([_fileSystem.Path.Combine(destination, "tool.sh")]);
    }

    // One ustar symbolic-link header with an empty link name, then the two empty blocks that end a tar.
    private static byte[] TarGzWithEmptySymbolicLink(string name)
    {
        var tar = new byte[512 * 3];
        Encoding.ASCII.GetBytes(name).CopyTo(tar, 0);
        Encoding.ASCII.GetBytes("0000777\0").CopyTo(tar, 100);
        Encoding.ASCII.GetBytes("0000000\0").CopyTo(tar, 108);
        Encoding.ASCII.GetBytes("0000000\0").CopyTo(tar, 116);
        Encoding.ASCII.GetBytes("00000000000\0").CopyTo(tar, 124);
        Encoding.ASCII.GetBytes("00000000000\0").CopyTo(tar, 136);
        Encoding.ASCII.GetBytes("        ").CopyTo(tar, 148);
        tar[156] = (byte)'2';
        Encoding.ASCII.GetBytes("ustar\0" + "00").CopyTo(tar, 257);
        var checksum = tar.Take(512).Sum(value => value);
        Encoding.ASCII.GetBytes(Convert.ToString(checksum, 8).PadLeft(6, '0') + "\0 ").CopyTo(tar, 148);

        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Fastest))
        {
            gzip.Write(tar);
        }

        return output.ToArray();
    }

    private string Write(string name, byte[] content)
    {
        var path = _fileSystem.Path.Combine(_root, name);
        _fileSystem.File.WriteAllBytes(path, content);
        return path;
    }

    private Task<IReadOnlyList<string>> Extract(string archive) =>
        new SteamCmdArchiveExtractor(_fileSystem, new SteamCmdArchiveReader(_fileSystem), new PathContainment(_fileSystem, new FixedAppDataLocation("unused"))).ExtractAsync(
            archive,
            _fileSystem.Path.Combine(_root, "out"),
            CancellationToken.None);
}