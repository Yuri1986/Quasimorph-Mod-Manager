using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Import.Models;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.ModBackups.Services;
using QMM.Core.Storage.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.ModBackups.WhenReadingBackup;

/// <summary>
/// Spec "Mod backups": importing a backup reads <c>qmm-backup.json</c>, so a Workshop or GitHub mod comes back with its
/// source; anything QMM can't trust or update is imported like any archive.
/// </summary>
public class ForMetadata : BackupTestBase
{
    private const string WorkshopMetadata = """
        {
          "format": "qmm-mod-backup",
          "version": 1,
          "createdAt": "2026-12-08T21:30:00+00:00",
          "mod": {
            "folder": "3469678797 Mod Configuration Menu",
            "title": "Mod Configuration Menu",
            "uniqueModName": "Crynano_ModConfigMenu",
            "source": { "kind": "workshop", "workshopId": 3469678797 },
            "timeUpdated": "2026-11-30T08:00:00+00:00",
            "installedAt": "2026-12-01T10:00:00+00:00"
          }
        }
        """;

    private string Staging => FileSystem.Path.Combine(Root, "staging", "1");

    private ModBackupReader CreateReader() =>
        new(
            FileSystem,
            [
                new WorkshopSourceRestorer(new WorkshopModSourceFactory(FileSystem, new PathContainment(FileSystem, Location), new FolderNameSanitizer(), new FakeSettingsMonitor())),
                new GitHubSourceRestorer(new GitHubUrls(), new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()), Location, NullLogger<GitHubSourceRestorer>.Instance),
            ],
            Location,
            NullLogger<ModBackupReader>.Instance);

    private FoundModRoot Stage(string folder, string uniqueModName, string? metadata, string? parent = null)
    {
        var top = parent is null ? Staging : FileSystem.Path.Combine(Staging, parent);
        var path = FileSystem.Path.Combine(top, folder);
        FileSystem.Directory.CreateDirectory(path);
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(path, "modmanifest.json"), "{}");
        if (metadata is not null)
        {
            FileSystem.File.WriteAllText(FileSystem.Path.Combine(top, "qmm-backup.json"), metadata);
        }

        return new FoundModRoot(
            path,
            parent is null ? folder : $"{parent}/{folder}",
            new ManifestReadResult(ManifestStatus.Valid, new ModManifest(uniqueModName, [], []), null));
    }

    [Test]
    public async Task AWorkshopBackup_ComesBackWithItsIdTitleBaselineAndFolderName()
    {
        var root = Stage("3469678797 Mod Configuration Menu", "Crynano_ModConfigMenu", WorkshopMetadata);

        var restored = await CreateReader().ReadAsync(Staging, [root]);

        await Assert.That(restored).IsNotNull();
        await Assert.That(restored!.Root).IsEqualTo(root);
        var source = (WorkshopItemSource)restored.Source;
        await Assert.That(source.WorkshopId).IsEqualTo(3469678797UL);
        await Assert.That(source.Title).IsEqualTo("Mod Configuration Menu");
        await Assert.That(source.TimeUpdated).IsEqualTo(new DateTimeOffset(2026, 11, 30, 8, 0, 0, TimeSpan.Zero));
        await Assert.That(source.SourceFolder).IsEqualTo(root.Path);
        await Assert.That(source.GetNewFolderName(root.Manifest.Manifest!)).IsEqualTo("3469678797 Mod Configuration Menu");
        await Assert.That(source.IsSameMod(new ModStateEntry("other", "t", "Crynano_ModConfigMenu", new WorkshopModSource(3469678797), null, Clock.UtcNow))).IsTrue();
        await Assert.That(source.Source).IsEqualTo(new WorkshopModSource(3469678797));
    }

    [Test]
    public async Task APinnedWorkshopBackup_ComesBackPinned()
    {
        var metadata = WorkshopMetadata.Replace(
            "\"kind\": \"workshop\", \"workshopId\": 3469678797",
            "\"kind\": \"workshop\", \"workshopId\": 3469678797, \"pinned\": true",
            StringComparison.Ordinal);
        var root = Stage("3469678797 Mod Configuration Menu", "Crynano_ModConfigMenu", metadata);

        var restored = await CreateReader().ReadAsync(Staging, [root]);

        await Assert.That(restored!.Source.Source).IsEqualTo(new WorkshopModSource(3469678797, Pinned: true));
    }

    [Test]
    public async Task AGitHubBackup_ReinstallsIntoItsOwnTrackedFolder()
    {
        var root = Stage("NBKRedSpy_SortToTabs", "NBKRedSpy_SortToTabs", """
            {
              "format": "qmm-mod-backup", "version": 1, "createdAt": "2026-12-08T21:30:00+00:00",
              "mod": {
                "folder": "SortToTabs", "title": "Sort to tabs", "uniqueModName": "NBKRedSpy_SortToTabs",
                "source": { "kind": "github", "owner": "NBKRedSpy", "repo": "QM_SortToTabs", "assetPattern": "QM_SortToTabs-*.zip",
                            "tag": "v1.4.2", "publishedAt": "2026-11-02T00:00:00+00:00", "includePrerelease": false, "pinned": false }
              }
            }
            """);

        var restored = await CreateReader().ReadAsync(Staging, [root]);

        var source = (GitHubReleaseModSource)restored!.Source;
        await Assert.That(source.Source.FullName).IsEqualTo("NBKRedSpy/QM_SortToTabs");
        await Assert.That(source.Source.Tag).IsEqualTo("v1.4.2");
        await Assert.That(source.TrackedFolder).IsEqualTo("SortToTabs");
        await Assert.That(source.IsSameMod(new ModStateEntry("SortToTabs", "t", "x", source.Source, null, Clock.UtcNow))).IsTrue();
        await Assert.That(source.IsSameMod(new ModStateEntry("Other copy", "t", "x", source.Source, null, Clock.UtcNow))).IsFalse();
    }

    [Test]
    public async Task AnUnpackedBackupImportedAsAFolder_IsFoundInItsOnlySubfolder()
    {
        var root = Stage("3469678797 Mod Configuration Menu", "Crynano_ModConfigMenu", WorkshopMetadata, parent: "MCM backup");

        var restored = await CreateReader().ReadAsync(Staging, [root]);

        await Assert.That(restored?.Source).IsTypeOf<WorkshopItemSource>();
    }

    [Test]
    public async Task WithoutMetadata_ItIsAnArchive()
    {
        var root = Stage("ShowHunger", "NBKRedSpy_ShowHunger", metadata: null);

        await Assert.That(await CreateReader().ReadAsync(Staging, [root])).IsNull();
    }

    [Test]
    [Arguments("not json")]
    [Arguments("""{ "format": "qmm-mod-list", "version": 1, "createdAt": "2026-12-08T21:30:00+00:00" }""")]
    [Arguments("""{ "format": "qmm-mod-backup", "version": 2, "createdAt": "2026-12-08T21:30:00+00:00", "mod": null }""")]
    [Arguments("""{ "format": "qmm-mod-backup", "version": 0, "createdAt": "2026-12-08T21:30:00+00:00", "mod": null }""")]
    [Arguments("""{ "format": "qmm-mod-backup", "version": 1, "createdAt": "2026-12-08T21:30:00+00:00" }""")]
    [Arguments("""{ "format": "qmm-mod-backup", "version": 1, "createdAt": "2026-12-08T21:30:00+00:00", "mod": { "folder": "A", "title": "A", "uniqueModName": "Crynano_ModConfigMenu" } }""")]
    [Arguments("""{ "format": "qmm-mod-backup", "version": 1, "createdAt": "2026-12-08T21:30:00+00:00", "mod": { "folder": "A", "title": "A", "uniqueModName": "Crynano_ModConfigMenu", "source": { "kind": "steam" } } }""")]
    public async Task MetadataQmmCantUse_IsIgnored(string metadata)
    {
        var root = Stage("MCM", "Crynano_ModConfigMenu", metadata);

        await Assert.That(await CreateReader().ReadAsync(Staging, [root])).IsNull();
    }

    [Test]
    [Arguments("""{ "kind": "github", "owner": "a/b", "repo": "c", "assetPattern": "*.zip", "tag": "v1", "includePrerelease": false }""")]
    [Arguments("""{ "kind": "github", "owner": "owner", "repo": "..", "assetPattern": "*.zip", "tag": "v1", "includePrerelease": false }""")]
    [Arguments("""{ "kind": "github", "owner": "owner", "repo": "repo", "assetPattern": "", "tag": "v1", "includePrerelease": false }""")]
    public async Task AnInvalidGitHubRepository_IsImportedAsAnArchive(string source)
    {
        var root = Stage("Mod", "Mod", $$"""
            { "format": "qmm-mod-backup", "version": 1, "createdAt": "2026-12-08T21:30:00+00:00",
              "mod": { "folder": "Mod", "title": "Mod", "uniqueModName": "Mod", "source": {{source}} } }
            """);

        await Assert.That(await CreateReader().ReadAsync(Staging, [root])).IsNull();
    }

    [Test]
    public async Task AGitHubRepositoryTooLongForAnAddress_IsImportedAsAnArchive()
    {
        var owner = new string('a', 70_000);
        var root = Stage("Mod", "Mod", $$"""
            { "format": "qmm-mod-backup", "version": 1, "createdAt": "2026-12-08T21:30:00+00:00",
              "mod": { "folder": "Mod", "title": "Mod", "uniqueModName": "Mod",
                "source": { "kind": "github", "owner": "{{owner}}", "repo": "repo", "assetPattern": "*.zip", "tag": "v1", "includePrerelease": false } } }
            """);

        await Assert.That(await CreateReader().ReadAsync(Staging, [root])).IsNull();
    }

    [Test]
    [Arguments("""{ "kind": "manual" }""")]
    [Arguments("""{ "kind": "archive", "fileName": "Mod.zip", "sha256": null, "importedAt": "2026-12-01T10:00:00+00:00" }""")]
    public async Task AModQmmCantUpdate_IsImportedAsAnArchive(string source)
    {
        var root = Stage("Mod", "Mod", $$"""
            { "format": "qmm-mod-backup", "version": 1, "createdAt": "2026-12-08T21:30:00+00:00",
              "mod": { "folder": "Mod", "title": "Mod", "uniqueModName": "Mod", "source": {{source}} } }
            """);

        await Assert.That(await CreateReader().ReadAsync(Staging, [root])).IsNull();
    }

    [Test]
    public async Task MetadataNamingAModTheBackupDoesntHold_IsIgnored()
    {
        var root = Stage("ShowHunger", "NBKRedSpy_ShowHunger", WorkshopMetadata);

        await Assert.That(await CreateReader().ReadAsync(Staging, [root])).IsNull();
    }

    [Test]
    public async Task OfTwoMatchingMods_TheOneInTheRecordedFolderIsRestored()
    {
        var other = Stage("Copy", "Crynano_ModConfigMenu", metadata: null);
        var recorded = Stage("3469678797 Mod Configuration Menu", "Crynano_ModConfigMenu", WorkshopMetadata);

        var restored = await CreateReader().ReadAsync(Staging, [other, recorded]);

        await Assert.That(restored!.Root).IsEqualTo(recorded);
    }
}