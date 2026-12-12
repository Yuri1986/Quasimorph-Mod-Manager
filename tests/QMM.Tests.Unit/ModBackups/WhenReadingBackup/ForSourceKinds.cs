using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.Import.Models;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModBackups.Abstractions;
using QMM.Core.ModBackups.Models;
using QMM.Core.ModBackups.Services;

namespace QMM.Tests.Unit.ModBackups.WhenReadingBackup;

/// <summary>
/// The reader over scripted per-kind restorers.
/// </summary>
public class ForSourceKinds : BackupTestBase
{
    private readonly IModSourceRestorer _other = Substitute.For<IModSourceRestorer>();
    private readonly IModSourceRestorer _workshop = Substitute.For<IModSourceRestorer>();

    private string Staging => FileSystem.Path.Combine(Root, "staging", "1");

    private ModBackupReader CreateReader() => new(FileSystem, [_other, _workshop], Location, NullLogger<ModBackupReader>.Instance);

    private FoundModRoot Stage()
    {
        var path = FileSystem.Path.Combine(Staging, "1 Mod");
        FileSystem.Directory.CreateDirectory(path);
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(Staging, "qmm-backup.json"), """
            { "format": "qmm-mod-backup", "version": 1, "createdAt": "2026-12-08T21:30:00+00:00",
              "mod": { "folder": "1 Mod", "title": "Mod", "uniqueModName": "Mod", "source": { "kind": "workshop", "workshopId": 1 } } }
            """);
        return new FoundModRoot(path, "1 Mod", new ManifestReadResult(ManifestStatus.Valid, new ModManifest("Mod", [], []), null));
    }

    [Test]
    public async Task TheRestorerOfTheRecordedKind_RestoresTheSource()
    {
        var root = Stage();
        var source = Substitute.For<IModSource>();
        _workshop.Handles(Arg.Is<ModBackupEntry>(entry => entry.Source is WorkshopModSource)).Returns(true);
        _workshop.Restore(root, Arg.Any<ModBackupEntry>()).Returns(source);

        var restored = await CreateReader().ReadAsync(Staging, [root]);

        await Assert.That(restored).IsEqualTo(new RestoredMod(root, source));
        _other.DidNotReceiveWithAnyArgs().Restore(default!, default!);
        _workshop.Received(1).Restore(root, Arg.Is<ModBackupEntry>(entry => entry.Folder == "1 Mod" && entry.Source == new WorkshopModSource(1, false)));
    }

    [Test]
    public async Task WithoutARestorerForTheKind_ItIsAnArchive()
    {
        var root = Stage();

        await Assert.That(await CreateReader().ReadAsync(Staging, [root])).IsNull();
    }

    [Test]
    public async Task ASourceTheRestorerCantTrust_IsAnArchive()
    {
        var root = Stage();
        _workshop.Handles(Arg.Any<ModBackupEntry>()).Returns(true);
        _workshop.Restore(root, Arg.Any<ModBackupEntry>()).Returns((IModSource?)null);

        await Assert.That(await CreateReader().ReadAsync(Staging, [root])).IsNull();
    }
}