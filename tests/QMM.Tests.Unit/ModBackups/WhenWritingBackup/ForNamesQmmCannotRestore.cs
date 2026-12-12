using QMM.Core.Library.Models;
using QMM.Core.ModBackups.Exceptions;

using TUnit.Core.Enums;

namespace QMM.Tests.Unit.ModBackups.WhenWritingBackup;

/// <summary>
/// Spec "Mod backups": a name the restore would refuse (<c>:</c>) or split into folders (<c>\</c>) fails the backup,
/// naming the file, so the user learns it when backing up rather than when restoring. Only Linux allows such names.
/// </summary>
public class ForNamesQmmCannotRestore : BackupTestBase
{
    [Test]
    [RunOn(OS.Linux)]
    [Arguments("notes:v2.txt")]
    [Arguments(@"config\keys.ini")]
    public async Task AFile_FailsTheBackup_NamingIt_AndWritesNothing(string fileName)
    {
        var mod = WriteMod("ShowHunger", "NBKRedSpy_ShowHunger", new ManualModSource(), files: "data/ok.txt");
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(mod.FolderPath, "data", fileName), "text");
        var path = FileSystem.Path.Combine(BackupFolder, "hunger.zip");

        var exception = await Assert.ThrowsAsync<ModBackupException>(() => CreateWriter().WriteAsync(mod, path));

        await Assert.That(exception!.Message).Contains(FileSystem.Path.Combine(mod.FolderPath, "data", fileName));
        await Assert.That(FileSystem.Directory.GetFiles(BackupFolder)).IsEmpty();
    }

    [Test]
    [RunOn(OS.Linux)]
    public async Task AFolder_FailsTheBackup_NamingIt()
    {
        var mod = WriteMod("ShowHunger", "NBKRedSpy_ShowHunger", new ManualModSource(), files: "a:b/ok.txt");
        var path = FileSystem.Path.Combine(BackupFolder, "hunger.zip");

        var exception = await Assert.ThrowsAsync<ModBackupException>(() => CreateWriter().WriteAsync(mod, path));

        await Assert.That(exception!.Message).Contains(FileSystem.Path.Combine(mod.FolderPath, "a:b"));
        await Assert.That(FileSystem.Directory.GetFiles(BackupFolder)).IsEmpty();
    }

    [Test]
    public async Task TheModFolder_FailsTheBackup_NamingIt()
    {
        var mod = WriteMod("ShowHunger", "NBKRedSpy_ShowHunger", new ManualModSource()) with { Folder = "Show:Hunger" };
        var path = FileSystem.Path.Combine(BackupFolder, "hunger.zip");

        var exception = await Assert.ThrowsAsync<ModBackupException>(() => CreateWriter().WriteAsync(mod, path));

        await Assert.That(exception!.Message).Contains("Show:Hunger");
        await Assert.That(FileSystem.Directory.GetFiles(BackupFolder)).IsEmpty();
    }
}