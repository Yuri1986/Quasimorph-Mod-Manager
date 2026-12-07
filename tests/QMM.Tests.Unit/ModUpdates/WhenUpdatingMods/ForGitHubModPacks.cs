using System.IO.Abstractions.TestingHelpers;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Import.Abstractions;
using QMM.Core.Import.Exceptions;
using QMM.Core.Import.Models;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Archives.Services;
using QMM.Tests.Common.GitHub.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenUpdatingMods;

/// <summary>
/// Updates through the real <see cref="GitHubReleaseInstaller" />: one repository ships a mod pack, and its mods differ
/// in the pre-release option (spec "Mod updates", Check details).
/// </summary>
public class ForGitHubModPacks
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "qmm-github-pack-update");
    private static readonly DateTimeOffset StablePublished = new(2026, 9, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset BetaPublished = new(2026, 10, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly LibraryFixture _fixture = new();
    private readonly IGitHubReleaseClient _client = Substitute.For<IGitHubReleaseClient>();
    private readonly ScriptedGitHubChoices _choices = new();
    private readonly IStagingArea _staging = Substitute.For<IStagingArea>();
    private readonly IImportPreparer _preparer = Substitute.For<IImportPreparer>();
    private readonly IModInstaller _installer = Substitute.For<IModInstaller>();
    private readonly List<GitHubReleaseModSource> _installed = [];
    private readonly ModUpdater _updater;
    private readonly List<string> _stableMods = ["ModA", "ModB"];
    private readonly List<string> _betaMods = ["ModA", "ModB"];
    private readonly Dictionary<string, string[]> _packageOf = new(StringComparer.Ordinal);
    private readonly GitHubReleaseInstaller _gitHubInstaller;
    private int _stagingCount;

    public ForGitHubModPacks()
    {
        var installer = _gitHubInstaller = new GitHubReleaseInstaller(
            _client,
            _choices,
            new GitHubReleasePackageFetcher(
                new GitHubTargetChooser(new GitHubAssetSelector(new ArchiveExtractorBuilder().Build()), _choices),
                Substitute.For<IGitHubDownloader>(),
                _staging,
                _preparer,
                new MockFileSystem(),
                NullLogger<GitHubReleasePackageFetcher>.Instance),
            new GitHubInstallPlanner(new FixedAppDataLocation(Path.GetTempPath())),
            _installer,
            new FixedAppDataLocation(Path.GetTempPath()),
            NullLogger<GitHubReleaseInstaller>.Instance);
        _updater = new ModUpdater(
            Substitute.For<IWorkshopApiClient>(),
            new WorkshopInstallPlanner(),
            Substitute.For<IWorkshopItemsInstaller>(),
            installer,
            NullLogger<ModUpdater>.Instance);
        _staging.CreateFolder().Returns(_ => Path.Combine(Root, $"download{++_stagingCount}"));
        _client.GetReleaseAsync("o", "pack", null, false, Arg.Any<CancellationToken>()).Returns(GitHubReleaseLookup.Found(
            new GitHubReleaseBuilder().Repository("o/pack").Tag("1.2").PublishedAt(StablePublished).Assets("Pack-stable.zip").Build()));
        _client.GetReleaseAsync("o", "pack", null, true, Arg.Any<CancellationToken>()).Returns(GitHubReleaseLookup.Found(
            new GitHubReleaseBuilder().Repository("o/pack").Tag("1.3-beta").PublishedAt(BetaPublished).Prerelease()
                .Assets("Pack-beta.zip").Build()));
        _preparer.PrepareArchiveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var file = Path.GetFileName(call.Arg<string>());
            IReadOnlyList<string> mods = _packageOf.TryGetValue(file, out var own)
                ? own
                : file.Contains("beta", StringComparison.Ordinal) ? _betaMods : _stableMods;
            return new ImportPackage(
                file,
                Path.Combine(Root, "extracted"),
                [.. mods.Select(name => new FoundModRoot(
                    Path.Combine(Root, "extracted", file, name),
                    name,
                    new ManifestReadResult(ManifestStatus.Valid, new ModManifest(name, [], []), null)))],
                new ArchiveModSource(file, "00", FakeClock.DefaultStart));
        });
        _installer.InstallAsync(Arg.Any<IModSource>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var source = (GitHubReleaseModSource)call.Arg<IModSource>();
            _installed.Add(source);
            var name = Path.GetFileName(source.SourceFolder);
            return new ModInstallResult(ModInstallStatus.Installed, name, name, TargetFolderReason.New, [], [], false, [], []);
        });
    }

    private InstalledMod Mod(string uniqueModName, bool includePrerelease, string? folder = null) => _fixture.Mod(
        folder ?? uniqueModName,
        uniqueModName,
        new GitHubModSource("o", "pack", includePrerelease ? "Pack-beta.zip" : "Pack-stable.zip", "1.1", null, includePrerelease),
        state: new ModStateEntry(folder ?? uniqueModName, $"{uniqueModName} title", uniqueModName, new ManualModSource(), null, FakeClock.DefaultStart));

    private InstalledMod SplitMod(string uniqueModName, string assetPattern) => _fixture.Mod(
        uniqueModName,
        uniqueModName,
        new GitHubModSource("o", "split", assetPattern, "1.1", null, false),
        state: new ModStateEntry(uniqueModName, $"{uniqueModName} title", uniqueModName, new ManualModSource(), null, FakeClock.DefaultStart));

    private void SplitReleaseHas(params string[] assets)
    {
        _client.GetReleaseAsync("o", "split", null, false, Arg.Any<CancellationToken>()).Returns(GitHubReleaseLookup.Found(
            new GitHubReleaseBuilder().Repository("o/split").Tag("1.2").PublishedAt(StablePublished).Assets(assets).Build()));
    }

    private void StableReleaseHolds(params string[] mods)
    {
        _stableMods.Clear();
        _stableMods.AddRange(mods);
    }

    private GitHubReleaseModSource InstalledFrom(string fileName, string uniqueModName) =>
        _installed.Single(source => source.SourceFolder == Path.Combine(Root, "extracted", fileName, uniqueModName));

    [Test]
    public async Task EachMod_GetsTheReleaseOfItsOwnGroup_WithItsOwnPreReleaseOption_WithoutThePicker()
    {
        var result = await _updater.UpdateAsync([Mod("ModA", includePrerelease: true), Mod("ModB", includePrerelease: false)]);

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(result.Updated).IsEquivalentTo(["ModA title", "ModB title"]);
        await Assert.That(_installed.Count).IsEqualTo(2);
        await Assert.That(InstalledFrom("Pack-beta.zip", "ModA").Source)
            .IsEqualTo(new GitHubModSource("o", "pack", "Pack-beta.zip", "1.3-beta", BetaPublished, true));
        await Assert.That(InstalledFrom("Pack-stable.zip", "ModB").Source)
            .IsEqualTo(new GitHubModSource("o", "pack", "Pack-stable.zip", "1.2", StablePublished, false));
        await Assert.That(_installed.All(source => !source.IsOnlyModOfRelease)).IsTrue();
        await Assert.That(_installed.Select(source => source.TrackedFolder ?? string.Empty)).IsEquivalentTo(["ModA", "ModB"]);
        await Assert.That(_choices.ModQuestions).IsEmpty();
    }

    [Test]
    public async Task APackOfThreeMods_WithTwoInstalled_UpdatesOnlyThoseTwo()
    {
        StableReleaseHolds("ModA", "ModB", "ModC");

        var result = await _updater.UpdateAsync([Mod("ModA", false), Mod("ModC", false)]);

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(_installed.Select(source => Path.GetFileName(source.SourceFolder))).IsEquivalentTo(["ModA", "ModC"]);
        await Assert.That(_installed.Select(source => source.Source).Distinct().Single())
            .IsEqualTo(new GitHubModSource("o", "pack", "Pack-stable.zip", "1.2", StablePublished, false));
        await Assert.That(_choices.ModQuestions).IsEmpty();
    }

    [Test]
    public async Task AModMissingFromTheNewRelease_FailsWithItsTitle_AndTheOtherModUpdates()
    {
        StableReleaseHolds("ModA", "ModC");

        var result = await _updater.UpdateAsync([Mod("ModA", false), Mod("ModB", false)]);

        await Assert.That(result.Failures.Single().Error).IsEqualTo("ModB title: the release no longer contains this mod.");
        await Assert.That(_installed.Select(source => Path.GetFileName(source.SourceFolder))).IsEquivalentTo(["ModA"]);
        await Assert.That(_installed.Single().Source)
            .IsEqualTo(new GitHubModSource("o", "pack", "Pack-stable.zip", "1.2", StablePublished, false));
        await Assert.That(_installed.Single().IsOnlyModOfRelease).IsFalse();
    }

    [Test]
    public async Task AModWithAnUnreadableManifest_FailsWithItsOwnReason_AndTheOtherModUpdates()
    {
        var unreadable = new InstalledMod(
            "Broken",
            Path.Combine(Root, "mods", "Broken"),
            ManifestReadResult.Missing,
            new GitHubModSource("o", "pack", "Pack-stable.zip", "1.1", null, false),
            new ModStateEntry("Broken", "Broken title", "Broken", new ManualModSource(), null, FakeClock.DefaultStart),
            null);

        var result = await _updater.UpdateAsync([Mod("ModA", false), unreadable]);

        await Assert.That(result.Failures.Single().Error)
            .IsEqualTo("Broken title: its modmanifest.json can't be read, so it can't be matched to the release.");
        await Assert.That(_installed.Select(source => Path.GetFileName(source.SourceFolder))).IsEquivalentTo(["ModA"]);
    }

    [Test]
    public async Task TwoInstalledCopiesOfOneMod_InstallTheReleasesCopyOnce()
    {
        var result = await _updater.UpdateAsync([Mod("ModA", false), Mod("ModA", false, "ModA-2")]);

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(_installed.Select(source => Path.GetFileName(source.SourceFolder))).IsEquivalentTo(["ModA"]);
    }

    [Test]
    public async Task ASingleModRepository_InstallsItsOnlyMod_IntoTheRepositorysFolder_AsBefore()
    {
        StableReleaseHolds("Renamed");

        var result = await _updater.UpdateAsync([Mod("ModA", false)]);

        await Assert.That(result.Failures).IsEmpty();
        var source = _installed.Single();
        await Assert.That(Path.GetFileName(source.SourceFolder)).IsEqualTo("Renamed");
        await Assert.That(source.IsOnlyModOfRelease).IsTrue();
        await Assert.That(source.TrackedFolder).IsEqualTo("ModA");
        await Assert.That(source.Source).IsEqualTo(new GitHubModSource("o", "pack", "Pack-stable.zip", "1.2", StablePublished, false));
    }

    [Test]
    public async Task ARepositoryWithOneFilePerMod_DownloadsEachFile_AndUpdatesEachMod()
    {
        SplitReleaseHas("ModA.zip", "ModB.zip");
        _packageOf["ModA.zip"] = ["ModA"];
        _packageOf["ModB.zip"] = ["ModB"];

        var result = await _updater.UpdateAsync([SplitMod("ModA", "ModA.zip"), SplitMod("ModB", "ModB.zip")]);

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(result.Updated).IsEquivalentTo(["ModA title, ModB title"]);
        await _preparer.Received(2).PrepareArchiveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        await Assert.That(InstalledFrom("ModA.zip", "ModA").Source)
            .IsEqualTo(new GitHubModSource("o", "split", "ModA.zip", "1.2", StablePublished, false));
        await Assert.That(InstalledFrom("ModB.zip", "ModB").Source)
            .IsEqualTo(new GitHubModSource("o", "split", "ModB.zip", "1.2", StablePublished, false));
        await Assert.That(_installed.All(source => !source.IsOnlyModOfRelease)).IsTrue();
        await _client.Received(1).GetReleaseAsync("o", "split", null, false, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ANewFileChosenForOneMod_GivesTheNewPatternOnlyToTheModsOfThatPattern()
    {
        SplitReleaseHas("ModA-v2.zip", "ModB.zip");
        _packageOf["ModA-v2.zip"] = ["ModA"];
        _packageOf["ModB.zip"] = ["ModB"];
        _choices.ChooseAsset = candidates => candidates.Single(asset => asset.Name == "ModA-v2.zip");

        var result = await _updater.UpdateAsync([SplitMod("ModA", "ModA-old.zip"), SplitMod("ModB", "ModB.zip")]);

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(_choices.AssetQuestions.Count).IsEqualTo(1);
        await Assert.That(InstalledFrom("ModA-v2.zip", "ModA").Source.AssetPattern)
            .IsEqualTo(new GitHubAssetSelector(new ArchiveExtractorBuilder().Build()).DerivePattern("ModA-v2.zip"));
        await Assert.That(InstalledFrom("ModB.zip", "ModB").Source.AssetPattern).IsEqualTo("ModB.zip");
    }

    [Test]
    public async Task OneFileFailingToDownload_FailsWithItsModsTitles_AndTheOtherFilesModUpdates()
    {
        SplitReleaseHas("ModA.zip", "ModB.zip");
        _packageOf["ModB.zip"] = ["ModB"];
        _preparer.PrepareArchiveAsync(Arg.Is<string>(file => Path.GetFileName(file) == "ModA.zip"), Arg.Any<CancellationToken>())
            .Returns<ImportPackage>(_ => throw new ModImportException("No mod found."));

        var result = await _updater.UpdateAsync([SplitMod("ModA", "ModA.zip"), SplitMod("ModB", "ModB.zip")]);

        await Assert.That(result.Failures.Single().Error).IsEqualTo("ModA title: No mod found.");
        await Assert.That(_installed.Select(source => Path.GetFileName(source.SourceFolder))).IsEquivalentTo(["ModB"]);
    }

    [Test]
    public async Task ACancelledFileChoice_NamesItsModsAsNotUpdated_AndOnlyTheOtherFilesModsCountAsUpdated()
    {
        SplitReleaseHas("ModA-v2.zip", "ModB.zip");
        _packageOf["ModA-v2.zip"] = ["ModA"];
        _packageOf["ModB.zip"] = ["ModB"];

        var result = await _updater.UpdateAsync([SplitMod("ModA", "ModA-old.zip"), SplitMod("ModB", "ModB.zip")]);

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(result.Cancelled).IsEmpty();
        await Assert.That(result.Updated).IsEquivalentTo(["ModB title"]);
        await Assert.That(result.Warnings).IsEquivalentTo(["ModA title: not updated (cancelled)."]);
        await Assert.That(_installed.Select(source => Path.GetFileName(source.SourceFolder))).IsEquivalentTo(["ModB"]);
    }

    [Test]
    public async Task EveryFileChoiceCancelled_CancelsTheGroup()
    {
        SplitReleaseHas("ModA-v2.zip", "ModB-v2.zip");

        var result = await _updater.UpdateAsync([SplitMod("ModA", "ModA-old.zip"), SplitMod("ModB", "ModB-old.zip")]);

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(result.Updated).IsEmpty();
        await Assert.That(result.Cancelled).IsEquivalentTo(["ModA title, ModB title"]);
        await Assert.That(result.Warnings).IsEmpty();
        await Assert.That(_installed).IsEmpty();
    }

    [Test]
    public async Task ACancelledDuplicatePromptForOneModOfAPack_NamesItAsNotUpdated_AndTheOtherModCountsAsUpdated()
    {
        _installer.InstallAsync(
                Arg.Is<IModSource>(source => Path.GetFileName(source.SourceFolder) == "ModA"),
                Arg.Any<CancellationToken>())
            .Returns(ModInstallResult.Cancelled("ModA", "ModA", TargetFolderReason.Tracked));

        var result = await _updater.UpdateAsync([Mod("ModA", false), Mod("ModB", false)]);

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(result.Cancelled).IsEmpty();
        await Assert.That(result.Updated).IsEquivalentTo(["ModB title"]);
        await Assert.That(result.Warnings).IsEquivalentTo(["ModA title: not updated (cancelled)."]);
    }

    [Test]
    public async Task AnUpdate_WithoutMods_WithAModOfAnotherSource_OrMixingGroups_IsRejected()
    {
        await Assert.That(() => _gitHubInstaller.UpdateAsync([])).Throws<ArgumentException>();
        await Assert.That(() => _gitHubInstaller.UpdateAsync([Mod("ModA", false), _fixture.Mod("Manual", "Manual")]))
            .Throws<ArgumentException>();
        await Assert.That(() => _gitHubInstaller.UpdateAsync(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => _gitHubInstaller.UpdateAsync([Mod("ModA", false), Mod("ModB", true)])).Throws<ArgumentException>();
        await Assert.That(() => _gitHubInstaller.UpdateAsync([Mod("ModA", false), SplitMod("ModB", "ModB.zip")]))
            .Throws<ArgumentException>();
        var pinned = _fixture.Mod("Pinned", "Pinned", new GitHubModSource("o", "pack", "Pack-stable.zip", "1.1", null, false, true));
        await Assert.That(() => _gitHubInstaller.UpdateAsync([pinned])).Throws<ArgumentException>();
    }
}