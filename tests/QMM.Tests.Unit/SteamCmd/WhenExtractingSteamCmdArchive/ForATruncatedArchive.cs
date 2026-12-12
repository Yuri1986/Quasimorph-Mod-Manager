using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Import.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenExtractingSteamCmdArchive;

/// <summary>
/// An archive cut short (an interrupted download) fails like any other damaged archive, instead of letting the
/// reader's <see cref="EndOfStreamException" /> escape.
/// </summary>
public sealed class ForATruncatedArchive
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly string _root;

    public ForATruncatedArchive()
    {
        _root = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-extract");
        _fileSystem.Directory.CreateDirectory(_root);
    }

    [Test]
    public async Task ATarGzCutInsideAnEntryIsReportedAsDamaged()
    {
        var whole = new TestArchive().File("steamcmd.sh", new string('x', 64 * 1024)).ToTarGz();
        var archive = _fileSystem.Path.Combine(_root, "steamcmd.tar.gz");
        _fileSystem.File.WriteAllBytes(archive, whole[..(whole.Length / 2)]);

        await Assert.That(() => new SteamCmdArchiveExtractor(_fileSystem, new SteamCmdArchiveReader(_fileSystem), new PathContainment(_fileSystem, new FixedAppDataLocation("unused"))).ExtractAsync(
                archive,
                _fileSystem.Path.Combine(_root, "out"),
                CancellationToken.None))
            .Throws<SteamCmdArchiveException>()
            .WithMessageMatching("The SteamCMD archive is damaged: *");
    }
}