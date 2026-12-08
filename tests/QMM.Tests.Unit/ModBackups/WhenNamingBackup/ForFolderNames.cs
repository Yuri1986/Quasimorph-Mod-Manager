using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.ModBackups.Services;
using QMM.Core.Storage.Services;

namespace QMM.Tests.Unit.ModBackups.WhenNamingBackup;

/// <summary>
/// Spec "Mod backups": a backup's default name is its folder name and the UTC date, safe on every OS, numbered when
/// the name is taken.
/// </summary>
public class ForFolderNames : BackupTestBase
{
    private ModBackupFileNamer CreateNamer() =>
        new(FileSystem, new FolderNameSanitizer(), new FreePathFinder(FileSystem), Clock);

    [Test]
    public async Task TheDefaultName_IsTheFolderAndTheDate()
    {
        var mod = WriteMod("3469678797 Mod Configuration Menu", "Crynano_ModConfigMenu", new WorkshopModSource(3469678797));

        await Assert.That(CreateNamer().DefaultName(mod)).IsEqualTo("3469678797 Mod Configuration Menu backup 2026-12-08.zip");
    }

    [Test]
    public async Task CharactersWindowsRefuses_AreReplaced()
    {
        // A Linux folder name may hold them; the zip should still open on Windows.
        var mod = WriteMod("Mod", "Mod", new ManualModSource()) with { Folder = "What? A: mod" };

        await Assert.That(CreateNamer().DefaultName(mod)).IsEqualTo("What A mod backup 2026-12-08.zip");
    }

    [Test]
    public async Task ATakenName_GetsANumber()
    {
        var mod = WriteMod("ShowHunger", "NBKRedSpy_ShowHunger", new ManualModSource());
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(BackupFolder, "ShowHunger backup 2026-12-08.zip"), "taken");
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(BackupFolder, "ShowHunger backup 2026-12-08 (2).zip"), "taken");

        var path = CreateNamer().FreePath(BackupFolder, mod);

        await Assert.That(path).IsEqualTo(FileSystem.Path.Combine(BackupFolder, "ShowHunger backup 2026-12-08 (3).zip"));
    }
}