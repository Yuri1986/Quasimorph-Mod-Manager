using System.IO.Abstractions;

using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Import.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.Integration.SteamCmd.WhenExtractingOnDisk;

/// <summary>
/// CS-A1: a link's target was checked by its name alone, so an entry that went through a link created earlier in the
/// same archive could land outside the SteamCMD folder although every name looked inside. Real links on the real file
/// system; Linux only, because creating links on Windows needs extra rights.
/// </summary>
[ExcludeOn(OS.Windows)]
public sealed class ForLinkChains : IDisposable
{
    private readonly FileSystem _fileSystem = new();
    private readonly string _root = Path.Combine(Path.GetTempPath(), "qmm-steamcmd-links-" + Guid.NewGuid().ToString("N"));

    public ForLinkChains() => Directory.CreateDirectory(_root);

    // The SteamCMD folder sits one level below _root, so "its parent" is still inside the test's own folder.
    private string Destination => Path.Combine(_root, "steamcmd");

    [Test]
    public async Task AnEntryInsideALinkCreatedEarlier_IsRefused()
    {
        // d/l -> .. is the folder itself; d/l/x -> .. reads as d/x -> d, but on disk it is x -> the folder's parent.
        var archive = Write(new TestArchive()
            .Folder("d/")
            .Link("d/l", "..")
            .Link("d/l/x", "..")
            .File("x/evil", "x")
            .ToTarGz());

        await Assert.That(() => Extract(archive)).Throws<SteamCmdArchiveException>();
        await Assert.That(File.Exists(Path.Combine(_root, "evil"))).IsFalse();
    }

    [Test]
    public async Task ALinkWhoseTargetGoesThroughALinkCreatedEarlier_IsRefused()
    {
        // d/x -> .. is the folder itself, so y -> d/x/.. is the folder's parent on disk, though its name says d.
        var archive = Write(new TestArchive()
            .Folder("d/")
            .Link("d/x", "..")
            .Link("y", "d/x/..")
            .ToTarGz());

        await Assert.That(() => Extract(archive)).Throws<SteamCmdArchiveException>();
    }

    [Test]
    public async Task LinksThatStayInside_AreCreated()
    {
        var archive = Write(new TestArchive()
            .Folder("linux32/")
            .ExecutableFile("steamcmd.sh", "#!/bin/bash")
            .Link("linux32/up", "../steamcmd.sh")
            .Link("current", "linux32")
            .Link("again", "current")
            .ToTarGz());

        await Extract(archive);

        await Assert.That(File.ReadAllText(Path.Combine(Destination, "linux32", "up"))).IsEqualTo("#!/bin/bash");
        await Assert.That(File.ReadAllText(Path.Combine(Destination, "again", "up"))).IsEqualTo("#!/bin/bash");
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private string Write(byte[] content)
    {
        var path = Path.Combine(_root, "steamcmd.tar.gz");
        File.WriteAllBytes(path, content);
        return path;
    }

    private Task<IReadOnlyList<string>> Extract(string archive) =>
        new SteamCmdArchiveExtractor(_fileSystem, new SteamCmdArchiveReader(_fileSystem), new PathContainment(_fileSystem, new FixedAppDataLocation("unused"))).ExtractAsync(
            archive,
            Destination,
            CancellationToken.None);
}