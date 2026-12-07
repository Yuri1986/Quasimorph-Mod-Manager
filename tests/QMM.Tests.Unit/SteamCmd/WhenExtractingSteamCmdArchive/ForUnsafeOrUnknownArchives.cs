using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Services;
using QMM.Tests.Common.SteamCmd.Services;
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
        var archive = Write("steamcmd.tar.gz", new TestArchiveBuilder().File(name, "x").ToTarGz());

        await Assert.That(() => Extract(archive)).Throws<SteamCmdArchiveException>();
        await Assert.That(_fileSystem.File.Exists(_fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "evil.sh"))).IsFalse();
    }

    [Test]
    public async Task AZipEntryLeavingTheFolderIsRefused()
    {
        var archive = Write("steamcmd.zip", new TestArchiveBuilder().File("../evil.exe", "x").ToZip());

        await Assert.That(() => Extract(archive)).Throws<SteamCmdArchiveException>();
    }

    [Test]
    public async Task ASymbolicLinkPointingOutsideIsRefused()
    {
        var archive = Write("steamcmd.tar.gz", new TestArchiveBuilder().SymbolicLink("link", "../../etc/passwd").ToTarGz());

        await Assert.That(() => Extract(archive)).Throws<SteamCmdArchiveException>();
    }

    [Test]
    public async Task AnUnknownExtensionIsRefused()
    {
        var archive = Write("steamcmd.rar", [1, 2, 3]);

        await Assert.That(() => Extract(archive)).Throws<SteamCmdArchiveException>()
            .WithMessage("steamcmd.rar isn't a .zip or .tar.gz archive.");
    }

    [Test]
    public async Task AZipReportsItsUnixExecutables()
    {
        var archive = Write(
            "steamcmd.zip",
            new TestArchiveBuilder().File("steamcmd.exe", "MZ").File("tool.sh", "#!", executable: true).ToZip());
        var destination = _fileSystem.Path.Combine(_root, "out");

        var executables = await new SteamCmdArchiveExtractor(_fileSystem, new SteamCmdArchiveReader(_fileSystem))
            .ExtractAsync(archive, destination, CancellationToken.None);

        await Assert.That(_fileSystem.File.ReadAllText(_fileSystem.Path.Combine(destination, "steamcmd.exe"))).IsEqualTo("MZ");
        await Assert.That(executables).IsEquivalentTo([_fileSystem.Path.Combine(destination, "tool.sh")]);
    }

    private string Write(string name, byte[] content)
    {
        var path = _fileSystem.Path.Combine(_root, name);
        _fileSystem.File.WriteAllBytes(path, content);
        return path;
    }

    private Task<IReadOnlyList<string>> Extract(string archive) =>
        new SteamCmdArchiveExtractor(_fileSystem, new SteamCmdArchiveReader(_fileSystem)).ExtractAsync(
            archive,
            _fileSystem.Path.Combine(_root, "out"),
            CancellationToken.None);
}