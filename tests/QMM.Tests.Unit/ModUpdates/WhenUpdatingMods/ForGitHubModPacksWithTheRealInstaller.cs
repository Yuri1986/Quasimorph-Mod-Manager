using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Import.Abstractions;
using QMM.Core.Import.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Tests.Common.Archives.Services;
using QMM.Tests.Common.GitHub.Services;
using QMM.Tests.Common.Time.Services;
using QMM.Tests.Unit.Installation;

namespace QMM.Tests.Unit.ModUpdates.WhenUpdatingMods;

/// <summary>
/// GitHub updates through the real <see cref="GitHubReleaseInstaller" />, <c>ModInstaller</c> and
/// <c>TargetFolderSelector</c> on the in-memory file system: which folder each mod of the release lands in, and what
/// state records for it (spec "Mod updates", Check details).
/// </summary>
public class ForGitHubModPacksWithTheRealInstaller : InstallTestBase
{
    private const string VersionFile = "version.txt";
    private static readonly DateTimeOffset StablePublished = new(2026, 9, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset BetaPublished = new(2026, 10, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly IGitHubReleaseClient _client = Substitute.For<IGitHubReleaseClient>();
    private readonly ScriptedGitHubChoices _choices = new();
    private readonly IStagingArea _staging = Substitute.For<IStagingArea>();
    private readonly IImportPreparer _preparer = Substitute.For<IImportPreparer>();
    private readonly ModUpdater _updater;
    private readonly List<string> _stableMods = ["ModA", "ModB"];
    private readonly List<string> _betaMods = ["ModA", "ModB"];
    private int _stagingCount;

    public ForGitHubModPacksWithTheRealInstaller()
    {
        var installer = new GitHubReleaseInstaller(
            _client,
            _choices,
            new GitHubReleasePackageFetcher(
                new GitHubTargetChooser(new GitHubAssetSelector(new ArchiveExtractorBuilder().Build()), _choices),
                Substitute.For<IGitHubDownloader>(),
                _staging,
                _preparer,
                FileSystem,
                NullLogger<GitHubReleasePackageFetcher>.Instance),
            new GitHubInstallPlanner(Pipeline.Location),
            Pipeline.Installer,
            Pipeline.Location,
            NullLogger<GitHubReleaseInstaller>.Instance);
        _updater = new ModUpdater(
            Substitute.For<IWorkshopApiClient>(),
            new WorkshopInstallPlanner(),
            Substitute.For<IWorkshopItemsInstaller>(),
            installer,
            NullLogger<ModUpdater>.Instance);
        _staging.CreateFolder().Returns(_ => FileSystem.Path.Combine(Pipeline.StagingFolder, $"download{++_stagingCount}"));
        _client.GetReleaseAsync("o", "pack", null, false, Arg.Any<CancellationToken>()).Returns(GitHubReleaseLookup.Found(
            new GitHubReleaseBuilder().Repository("o/pack").Tag("1.2").PublishedAt(StablePublished).Assets("Pack-stable.zip").Build()));
        _client.GetReleaseAsync("o", "pack", null, true, Arg.Any<CancellationToken>()).Returns(GitHubReleaseLookup.Found(
            new GitHubReleaseBuilder().Repository("o/pack").Tag("1.3-beta").PublishedAt(BetaPublished).Prerelease()
                .Assets("Pack-beta.zip").Build()));
        _preparer.PrepareArchiveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var file = FileSystem.Path.GetFileName(call.Arg<string>());
            var isBeta = file.Contains("beta", StringComparison.Ordinal);
            var folder = FileSystem.Path.Combine(Pipeline.StagingFolder, $"extracted{++_stagingCount}");
            return new ImportPackage(
                file,
                folder,
                [.. (isBeta ? _betaMods : _stableMods).Select(name => new FoundModRoot(
                    Pipeline.WriteMod(
                        FileSystem.Path.Combine(folder, name),
                        name,
                        new Dictionary<string, string> { [VersionFile] = isBeta ? "1.3-beta" : "1.2" }),
                    name,
                    new ManifestReadResult(ManifestStatus.Valid, new ModManifest(name, [], []), null)))],
                new ArchiveModSource(file, "00", FakeClock.DefaultStart));
        });
    }

    private async Task InstallAsync(string folder, string uniqueModName, bool includePrerelease)
    {
        Pipeline.InstallManually(folder, uniqueModName, new Dictionary<string, string> { [VersionFile] = "1.1" });
        await Pipeline.StateStore.SetAsync(new ModStateEntry(
            folder,
            $"{uniqueModName} title",
            uniqueModName,
            new GitHubModSource("o", "pack", includePrerelease ? "Pack-beta.zip" : "Pack-stable.zip", "1.1", null, includePrerelease),
            null,
            FakeClock.DefaultStart));
    }

    private async Task<List<InstalledMod>> ModsAsync(params string[] folders)
    {
        var mods = await Pipeline.Scanner.ScanAsync(Pipeline.ModsFolder);
        return [.. folders.Select(folder => mods.Single(mod => mod.Folder == folder))];
    }

    private static void ReleaseHolds(List<string> release, params string[] mods)
    {
        release.Clear();
        release.AddRange(mods);
    }

    private string VersionIn(string folder) => FileSystem.File.ReadAllText(ModFile(folder, VersionFile));

    private async Task<string?> UniqueModNameIn(string folder) =>
        (await Pipeline.Scanner.ScanAsync(Pipeline.ModsFolder)).Single(mod => mod.Folder == folder).UniqueModName;

    private async Task<GitHubModSource> RecordedSourceOf(string folder) =>
        (GitHubModSource)(await Pipeline.StateStore.LoadAsync())[folder].Source;

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task EachModsFolder_GetsTheReleaseOfItsOwnGroup_AndStateRecordsItsOwnOption(bool betaGroupFirst)
    {
        await InstallAsync("ModA", "ModA", includePrerelease: true);
        await InstallAsync("ModB", "ModB", includePrerelease: false);
        var mods = await ModsAsync(betaGroupFirst ? ["ModA", "ModB"] : ["ModB", "ModA"]);

        var result = await _updater.UpdateAsync(mods);

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(VersionIn("ModA")).IsEqualTo("1.3-beta");
        await Assert.That(VersionIn("ModB")).IsEqualTo("1.2");
        await Assert.That(await RecordedSourceOf("ModA"))
            .IsEqualTo(new GitHubModSource("o", "pack", "Pack-beta.zip", "1.3-beta", BetaPublished, true));
        await Assert.That(await RecordedSourceOf("ModB"))
            .IsEqualTo(new GitHubModSource("o", "pack", "Pack-stable.zip", "1.2", StablePublished, false));
        await Assert.That(Pipeline.DuplicateResolver.Conflicts).IsEmpty();
        await Assert.That(_choices.ModQuestions).IsEmpty();
    }

    [Test]
    public async Task ABetaHoldingOnlyOneModOfThePack_GoesIntoThatModsFolder_NotIntoAnotherGroupsFolder()
    {
        await InstallAsync("Zeta", "Zeta", includePrerelease: true);
        await InstallAsync("Alpha", "Alpha", includePrerelease: false);
        ReleaseHolds(_betaMods, "Zeta");
        ReleaseHolds(_stableMods, "Zeta", "Alpha");

        var result = await _updater.UpdateAsync(await ModsAsync("Zeta", "Alpha"));

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(await UniqueModNameIn("Alpha")).IsEqualTo("Alpha");
        await Assert.That(VersionIn("Alpha")).IsEqualTo("1.2");
        await Assert.That(VersionIn("Zeta")).IsEqualTo("1.3-beta");
        await Assert.That(await RecordedSourceOf("Alpha"))
            .IsEqualTo(new GitHubModSource("o", "pack", "Pack-stable.zip", "1.2", StablePublished, false));
        await Assert.That(await RecordedSourceOf("Zeta"))
            .IsEqualTo(new GitHubModSource("o", "pack", "Pack-beta.zip", "1.3-beta", BetaPublished, true));
        await Assert.That(Pipeline.DuplicateResolver.Conflicts).IsEmpty();
    }

    [Test]
    public async Task APackThatShrinksToOneMod_UpdatesThatModInItsFolder_AndTheDroppedModFails()
    {
        await InstallAsync("ModA", "ModA", includePrerelease: false);
        await InstallAsync("ModB", "ModB", includePrerelease: false);
        ReleaseHolds(_stableMods, "ModB");

        var result = await _updater.UpdateAsync(await ModsAsync("ModA", "ModB"));

        await Assert.That(result.Updated).IsEquivalentTo(["ModB title"]);
        await Assert.That(result.Failures.Single().Error).IsEqualTo("ModA title: the release no longer contains this mod.");
        await Assert.That(await UniqueModNameIn("ModA")).IsEqualTo("ModA");
        await Assert.That(VersionIn("ModA")).IsEqualTo("1.1");
        await Assert.That(VersionIn("ModB")).IsEqualTo("1.2");
        await Assert.That((await RecordedSourceOf("ModA")).Tag).IsEqualTo("1.1");
        await Assert.That((await RecordedSourceOf("ModB")).Tag).IsEqualTo("1.2");
        await Assert.That(Pipeline.DuplicateResolver.Conflicts).IsEmpty();
    }

    [Test]
    public async Task OneSelectedModOfARepository_UpdatesInItsOwnFolder_NotInAnotherTrackedFolderOfTheRepository()
    {
        await InstallAsync("Zeta", "Zeta", includePrerelease: false);
        await InstallAsync("Alpha", "Alpha", includePrerelease: false);
        ReleaseHolds(_stableMods, "Zeta");

        var result = await _updater.UpdateAsync(await ModsAsync("Zeta"));

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(VersionIn("Zeta")).IsEqualTo("1.2");
        await Assert.That(VersionIn("Alpha")).IsEqualTo("1.1");
        await Assert.That(await UniqueModNameIn("Alpha")).IsEqualTo("Alpha");
        await Assert.That(Pipeline.DuplicateResolver.Conflicts).IsEmpty();
    }

    [Test]
    public async Task APackModInAFolderTheUserRenamed_UpdatesInPlace_WithoutADuplicatePromptOrThePicker()
    {
        await InstallAsync("My ModA", "ModA", includePrerelease: false);
        await InstallAsync("ModB", "ModB", includePrerelease: false);

        var result = await _updater.UpdateAsync(await ModsAsync("My ModA", "ModB"));

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(result.Updated).IsEquivalentTo(["ModA title, ModB title"]);
        await Assert.That(VersionIn("My ModA")).IsEqualTo("1.2");
        await Assert.That(VersionIn("ModB")).IsEqualTo("1.2");
        await Assert.That(FileSystem.Directory.Exists(ModPath("ModA"))).IsFalse();
        await Assert.That(await RecordedSourceOf("My ModA"))
            .IsEqualTo(new GitHubModSource("o", "pack", "Pack-stable.zip", "1.2", StablePublished, false));
        await Assert.That(Pipeline.DuplicateResolver.Conflicts).IsEmpty();
        await Assert.That(_choices.ModQuestions).IsEmpty();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task TwoCopiesOfAPackModInDifferentPreReleaseGroups_EachUpdateInTheirOwnFolder(bool betaGroupFirst)
    {
        await InstallAsync("ModA", "ModA", includePrerelease: false);
        await InstallAsync("ModA beta", "ModA", includePrerelease: true);
        var mods = await ModsAsync(betaGroupFirst ? ["ModA beta", "ModA"] : ["ModA", "ModA beta"]);

        var result = await _updater.UpdateAsync(mods);

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(VersionIn("ModA")).IsEqualTo("1.2");
        await Assert.That(VersionIn("ModA beta")).IsEqualTo("1.3-beta");
        await Assert.That(await RecordedSourceOf("ModA"))
            .IsEqualTo(new GitHubModSource("o", "pack", "Pack-stable.zip", "1.2", StablePublished, false));
        await Assert.That(await RecordedSourceOf("ModA beta"))
            .IsEqualTo(new GitHubModSource("o", "pack", "Pack-beta.zip", "1.3-beta", BetaPublished, true));
        await Assert.That((await Pipeline.Scanner.ScanAsync(Pipeline.ModsFolder)).Select(mod => mod.Folder))
            .IsEquivalentTo(["ModA", "ModA beta"]);

        // Each copy is installed into its own folder; the duplicate check names only the other copy.
        await Assert.That(Pipeline.DuplicateResolver.Conflicts.Select(conflict => (conflict.TargetFolder, conflict.OtherFolders.Single())))
            .IsEquivalentTo([("ModA", "ModA beta"), ("ModA beta", "ModA")]);
        await Assert.That(_choices.ModQuestions).IsEmpty();
    }

    [Test]
    public async Task TwoCopiesInOneGroup_UpdateTheFirst_AndWarnAboutTheOther()
    {
        await InstallAsync("ModA", "ModA", includePrerelease: false);
        await InstallAsync("ModA copy", "ModA", includePrerelease: false);

        var result = await _updater.UpdateAsync(await ModsAsync("ModA", "ModA copy"));

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(VersionIn("ModA")).IsEqualTo("1.2");
        await Assert.That(VersionIn("ModA copy")).IsEqualTo("1.1");
        await Assert.That(result.Warnings).IsEquivalentTo(["ModA title: " + GitHubReleaseInstaller.NotUpdatedOtherCopyWarning]);
        await Assert.That(result.Warnings.Single()).IsEqualTo("ModA title: not updated (another copy of this mod was updated).");
    }

    [Test]
    public async Task TwoCopiesInOneGroup_WithTheOtherReplaced_HaveNoWarning()
    {
        await InstallAsync("ModA", "ModA", includePrerelease: false);
        await InstallAsync("ModA copy", "ModA", includePrerelease: false);
        Pipeline.DuplicateResolver.Answer = Core.Installation.Models.DuplicateResolution.Replace;

        var result = await _updater.UpdateAsync(await ModsAsync("ModA", "ModA copy"));

        await Assert.That(VersionIn("ModA")).IsEqualTo("1.2");
        await Assert.That(FileSystem.Directory.Exists(ModPath("ModA copy"))).IsFalse();
        await Assert.That(result.Warnings).IsEmpty();
    }

    [Test]
    public async Task ARenamedModOfASingleModRepository_StillUpdatesInPlace()
    {
        await InstallAsync("OldFolder", "OldName", includePrerelease: false);
        ReleaseHolds(_stableMods, "NewName");

        var result = await _updater.UpdateAsync(await ModsAsync("OldFolder"));

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(result.Updated).IsEquivalentTo(["OldName title"]);
        await Assert.That(await UniqueModNameIn("OldFolder")).IsEqualTo("NewName");
        await Assert.That(VersionIn("OldFolder")).IsEqualTo("1.2");
        await Assert.That(FileSystem.Directory.Exists(ModPath("NewName"))).IsFalse();
        await Assert.That(await RecordedSourceOf("OldFolder"))
            .IsEqualTo(new GitHubModSource("o", "pack", "Pack-stable.zip", "1.2", StablePublished, false));
    }
}