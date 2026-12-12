using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Archives.Services;
using QMM.Core.Import.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModBackups.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Import.Services;
using QMM.Tests.Integration.Installation;

namespace QMM.Tests.Integration.ModBackups.WhenRestoringBackup;

/// <summary>
/// Spec "Mod backups" on a real file system (Windows and Linux runners): a backup written by QMM and imported again
/// brings the mod back with its source, through the preparer and the installer.
/// </summary>
public class ForBackedUpMods : OnDiskInstallTestBase
{
    private static readonly DateTimeOffset BackedUpBaseline = new(2026, 11, 30, 8, 0, 0, TimeSpan.Zero);

    private ImportFixture Import => field ??= new ImportFixture(FileSystem, Path.GetDirectoryName(Pipeline.GameFolder)!);

    private string BackupFolder => Path.Combine(Path.GetDirectoryName(Pipeline.GameFolder)!, "backups");

    private ModBackupWriter Writer() => new(
        FileSystem,
        new AtomicFileWriter(FileSystem),
        new PathContainment(FileSystem, Pipeline.Location),
        Pipeline.Clock,
        new ArchiveEntryPathResolver(FileSystem, new PathContainment(FileSystem, Pipeline.Location)),
        NullLogger<ModBackupWriter>.Instance);

    private async Task<InstalledMod> ScanAsync(string folder) =>
        (await Pipeline.Scanner.ScanAsync(Pipeline.ModsFolder)).Single(mod => mod.Folder == folder);

    private async Task<string> BackUpAsync(string folder)
    {
        Directory.CreateDirectory(BackupFolder);
        var path = Path.Combine(BackupFolder, folder + ".zip");
        await Writer().WriteAsync(await ScanAsync(folder), path);
        return path;
    }

    private async Task<ImportPackage> RestoreAsync(string path)
    {
        var package = await Import.Preparer.PrepareArchiveAsync(path);
        try
        {
            foreach (var root in package.Roots)
            {
                await Pipeline.Installer.InstallAsync(package.SourceFor(root));
            }
        }
        finally
        {
            await Import.Staging.DeleteFolderAsync(package.StagingFolder);
        }

        return package;
    }

    private async Task TrackAsync(string folder, string title, string uniqueModName, ModSource source, DateTimeOffset? timeUpdated) =>
        await Pipeline.StateStore.SetAsync(new ModStateEntry(folder, title, uniqueModName, source, timeUpdated, Pipeline.Clock.UtcNow));

    [Test]
    public async Task AWorkshopModBrokenByAnUpdate_ComesBackInItsFolder_WithItsSourceAndBaseline()
    {
        const string folder = "3469678797 Mod Configuration Menu";
        Pipeline.InstallManually(folder, "Crynano_ModConfigMenu", new Dictionary<string, string> { ["MCM.dll"] = "good", ["Sub/data.txt"] = "data" });
        await TrackAsync(folder, "Mod Configuration Menu", "Crynano_ModConfigMenu", new WorkshopModSource(3469678797), BackedUpBaseline);
        var backup = await BackUpAsync(folder);

        // A bad update replaced the files and moved the baseline on.
        File.WriteAllText(ModFile(folder, "MCM.dll"), "broken");
        await TrackAsync(folder, "Mod Configuration Menu", "Crynano_ModConfigMenu", new WorkshopModSource(3469678797), BackedUpBaseline.AddDays(5));

        var package = await RestoreAsync(backup);

        await Assert.That(package.Restored).IsNotNull();
        await Assert.That(ModsFolderEntries()).IsEquivalentTo([folder]);
        await Assert.That(File.ReadAllText(ModFile(folder, "MCM.dll"))).IsEqualTo("good");
        await Assert.That(File.ReadAllText(Path.Combine(ModPath(folder), "Sub", "data.txt"))).IsEqualTo("data");
        var entry = (await Pipeline.StateStore.LoadAsync())[folder];
        await Assert.That(entry.Source).IsEqualTo(new WorkshopModSource(3469678797));
        await Assert.That(entry.TimeUpdated).IsEqualTo(BackedUpBaseline);
        await Assert.That(entry.Title).IsEqualTo("Mod Configuration Menu");
        await Assert.That(Pipeline.DuplicateResolver.Conflicts).IsEmpty();
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task ARemovedWorkshopMod_ComesBackUnderItsRecordedFolderName()
    {
        const string folder = "3469678797 Mod Configuration Menu";
        Pipeline.InstallManually(folder, "Crynano_ModConfigMenu");
        await TrackAsync(folder, "Mod Configuration Menu", "Crynano_ModConfigMenu", new WorkshopModSource(3469678797), BackedUpBaseline);
        var backup = await BackUpAsync(folder);
        Directory.Delete(ModPath(folder), recursive: true);
        await Pipeline.StateStore.RemoveAsync(folder);

        await RestoreAsync(backup);

        await Assert.That(ModsFolderEntries()).IsEquivalentTo([folder]);
        var entry = (await Pipeline.StateStore.LoadAsync())[folder];
        await Assert.That(entry.Source).IsEqualTo(new WorkshopModSource(3469678797));
        await Assert.That(entry.TimeUpdated).IsEqualTo(BackedUpBaseline);
    }

    [Test]
    public async Task ARemovedGitHubMod_ComesBackWithItsRepositoryAndRelease()
    {
        const string folder = "NBKRedSpy_SortToTabs";
        var source = new GitHubModSource("NBKRedSpy", "QM_SortToTabs", "QM_SortToTabs-*.zip", "v1.4.2", BackedUpBaseline, IncludePrerelease: false);
        Pipeline.InstallManually(folder, "NBKRedSpy_SortToTabs");
        await TrackAsync(folder, "NBKRedSpy_SortToTabs", "NBKRedSpy_SortToTabs", source, null);
        var backup = await BackUpAsync(folder);
        Directory.Delete(ModPath(folder), recursive: true);
        await Pipeline.StateStore.RemoveAsync(folder);

        await RestoreAsync(backup);

        await Assert.That(ModsFolderEntries()).IsEquivalentTo([folder]);
        await Assert.That((await Pipeline.StateStore.LoadAsync())[folder].Source).IsEqualTo(source);
    }

    [Test]
    public async Task AManualMod_IsImportedAsAnArchiveFromTheBackupFile()
    {
        Pipeline.InstallManually("ShowHunger", "NBKRedSpy_ShowHunger", new Dictionary<string, string> { ["ShowHunger.dll"] = "dll" });
        var backup = await BackUpAsync("ShowHunger");
        Directory.Delete(ModPath("ShowHunger"), recursive: true);

        var package = await RestoreAsync(backup);

        await Assert.That(package.Restored).IsNull();
        await Assert.That(ModsFolderEntries()).IsEquivalentTo(["NBKRedSpy_ShowHunger"]);
        var source = (await Pipeline.StateStore.LoadAsync())["NBKRedSpy_ShowHunger"].Source;
        await Assert.That(((ArchiveModSource)source).FileName).IsEqualTo("ShowHunger.zip");
    }
}