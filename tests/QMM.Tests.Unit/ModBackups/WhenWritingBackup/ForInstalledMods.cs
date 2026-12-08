using System.Text.Json;

using QMM.Core.Library.Models;
using QMM.Core.ModBackups.Exceptions;

namespace QMM.Tests.Unit.ModBackups.WhenWritingBackup;

/// <summary>
/// Spec "Mod backups": a backup is a zip with <c>qmm-backup.json</c> first and the mod's folder under its own name.
/// </summary>
public class ForInstalledMods : BackupTestBase
{
    [Test]
    public async Task WritesTheMetadataFirst_ThenEveryFileUnderTheFolderName()
    {
        var installedAt = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var timeUpdated = new DateTimeOffset(2026, 11, 30, 8, 0, 0, TimeSpan.Zero);
        var source = new WorkshopModSource(3469678797);
        var state = new ModStateEntry("3469678797 Mod Configuration Menu", "Mod Configuration Menu", "Crynano_ModConfigMenu", source, timeUpdated, installedAt);
        var mod = WriteMod(state.Folder, state.UniqueModName, source, state, "MCM.dll", "config/settings.json");
        FileSystem.Directory.CreateDirectory(FileSystem.Path.Combine(mod.FolderPath, "empty"));
        var path = FileSystem.Path.Combine(BackupFolder, "mcm.zip");

        await CreateWriter().WriteAsync(mod, path);

        await Assert.That(ZipEntries(path)).IsEquivalentTo(
        [
            "qmm-backup.json",
            "3469678797 Mod Configuration Menu/MCM.dll",
            "3469678797 Mod Configuration Menu/modmanifest.json",
            "3469678797 Mod Configuration Menu/config/settings.json",
            "3469678797 Mod Configuration Menu/empty/",
        ]);
        await Assert.That(ZipEntries(path)[0]).IsEqualTo("qmm-backup.json");
        await Assert.That(ZipText(path, "3469678797 Mod Configuration Menu/config/settings.json")).IsEqualTo("config/settings.json");

        using var metadata = JsonDocument.Parse(ZipText(path, "qmm-backup.json"));
        var root = metadata.RootElement;
        await Assert.That(root.GetProperty("format").GetString()).IsEqualTo("qmm-mod-backup");
        await Assert.That(root.GetProperty("version").GetInt32()).IsEqualTo(1);
        await Assert.That(root.GetProperty("createdAt").GetDateTimeOffset()).IsEqualTo(Clock.UtcNow);
        var entry = root.GetProperty("mod");
        await Assert.That(entry.GetProperty("folder").GetString()).IsEqualTo("3469678797 Mod Configuration Menu");
        await Assert.That(entry.GetProperty("title").GetString()).IsEqualTo("Mod Configuration Menu");
        await Assert.That(entry.GetProperty("uniqueModName").GetString()).IsEqualTo("Crynano_ModConfigMenu");
        await Assert.That(entry.GetProperty("source").GetProperty("kind").GetString()).IsEqualTo("workshop");
        await Assert.That(entry.GetProperty("source").GetProperty("workshopId").GetUInt64()).IsEqualTo(3469678797UL);
        await Assert.That(entry.GetProperty("timeUpdated").GetDateTimeOffset()).IsEqualTo(timeUpdated);
        await Assert.That(entry.GetProperty("installedAt").GetDateTimeOffset()).IsEqualTo(installedAt);
    }

    [Test]
    public async Task AGitHubMod_RecordsItsRepositoryAndRelease()
    {
        var source = new GitHubModSource("NBKRedSpy", "QM_SortToTabs", "QM_SortToTabs-*.zip", "v1.4.2", new DateTimeOffset(2026, 11, 2, 0, 0, 0, TimeSpan.Zero), IncludePrerelease: false);
        var mod = WriteMod("NBKRedSpy_SortToTabs", "NBKRedSpy_SortToTabs", source);
        var path = FileSystem.Path.Combine(BackupFolder, "sort.zip");

        await CreateWriter().WriteAsync(mod, path);

        using var metadata = JsonDocument.Parse(ZipText(path, "qmm-backup.json"));
        var recorded = metadata.RootElement.GetProperty("mod").GetProperty("source");
        await Assert.That(recorded.GetProperty("kind").GetString()).IsEqualTo("github");
        await Assert.That(recorded.GetProperty("owner").GetString()).IsEqualTo("NBKRedSpy");
        await Assert.That(recorded.GetProperty("repo").GetString()).IsEqualTo("QM_SortToTabs");
        await Assert.That(recorded.GetProperty("tag").GetString()).IsEqualTo("v1.4.2");
        await Assert.That(recorded.GetProperty("assetPattern").GetString()).IsEqualTo("QM_SortToTabs-*.zip");
    }

    [Test]
    public async Task AnExistingFile_IsReplaced()
    {
        var mod = WriteMod("ShowHunger", "NBKRedSpy_ShowHunger", new ManualModSource());
        var path = FileSystem.Path.Combine(BackupFolder, "hunger.zip");
        FileSystem.File.WriteAllText(path, "old");

        await CreateWriter().WriteAsync(mod, path);

        await Assert.That(ZipEntries(path)).Contains("ShowHunger/modmanifest.json");
        await Assert.That(FileSystem.Directory.GetFiles(BackupFolder)).IsEquivalentTo([path]);
    }

    [Test]
    public async Task AModWithoutManifest_IsRefused_AndNoFileIsWritten()
    {
        var mod = WriteMod("Broken", "Broken", new ManualModSource()) with { Manifest = ManifestReadResult.Missing };
        var path = FileSystem.Path.Combine(BackupFolder, "broken.zip");

        var exception = await Assert.ThrowsAsync<ModBackupException>(() => CreateWriter().WriteAsync(mod, path));

        await Assert.That(exception!.Message).Contains("no valid modmanifest.json");
        await Assert.That(FileSystem.Directory.GetFiles(BackupFolder)).IsEmpty();
    }

    [Test]
    public async Task APathInsideTheModFolder_IsRefused()
    {
        var mod = WriteMod("ShowHunger", "NBKRedSpy_ShowHunger", new ManualModSource());
        var path = FileSystem.Path.Combine(mod.FolderPath, "backup.zip");

        await Assert.ThrowsAsync<ModBackupException>(() => CreateWriter().WriteAsync(mod, path));

        await Assert.That(FileSystem.File.Exists(path)).IsFalse();
    }

    [Test]
    public async Task AFolderThatIsGone_FailsClearly_AndLeavesNoFile()
    {
        var mod = WriteMod("ShowHunger", "NBKRedSpy_ShowHunger", new ManualModSource());
        FileSystem.Directory.Delete(mod.FolderPath, recursive: true);
        var path = FileSystem.Path.Combine(BackupFolder, "hunger.zip");

        var exception = await Assert.ThrowsAsync<ModBackupException>(() => CreateWriter().WriteAsync(mod, path));

        await Assert.That(exception!.Message).StartsWith("ShowHunger couldn't be backed up");
        await Assert.That(FileSystem.Directory.GetFiles(BackupFolder)).IsEmpty();
    }
}