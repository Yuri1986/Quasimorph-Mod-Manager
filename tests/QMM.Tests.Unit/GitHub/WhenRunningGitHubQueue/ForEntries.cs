using System.IO.Abstractions.TestingHelpers;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Exceptions;
using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Import.Abstractions;
using QMM.Core.Import.Exceptions;
using QMM.Core.Import.Models;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Exceptions;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Archives.Services;
using QMM.Tests.Common.GitHub.Services;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.GitHub.WhenRunningGitHubQueue;

public class ForEntries
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "qmm-github-runner");
    private static readonly DateTimeOffset Published = new(2026, 8, 29, 0, 0, 0, TimeSpan.Zero);

    private readonly FakeDownloadQueue _queue = new();
    private readonly QueueActivity _activity = new();
    private readonly IGitHubReleaseClient _client = Substitute.For<IGitHubReleaseClient>();
    private readonly ScriptedGitHubChoices _choices = new();
    private readonly IGitHubDownloader _downloader = Substitute.For<IGitHubDownloader>();
    private readonly IStagingArea _staging = Substitute.For<IStagingArea>();
    private readonly IImportPreparer _preparer = Substitute.For<IImportPreparer>();
    private readonly IModInstaller _installer = Substitute.For<IModInstaller>();
    private readonly List<IModSource> _installed = [];
    private readonly FakeLogger<GitHubReleaseInstaller> _installerLog = new();
    private readonly FakeLogger<GitHubQueueRunner> _runnerLog = new();
    private readonly GitHubQueueRunner _runner;
    private int _stagingCount;

    public ForEntries()
    {
        _runner = new GitHubQueueRunner(
            _queue,
            new GitHubReleaseInstaller(
                _client,
                _choices,
                new GitHubReleasePackageFetcher(
                    new GitHubTargetChooser(new GitHubAssetSelector(new ArchiveExtractorBuilder().Build()), _choices),
                    _downloader,
                    _staging,
                    _preparer,
                    new MockFileSystem(),
                    NullLogger<GitHubReleasePackageFetcher>.Instance),
                new GitHubInstallPlanner(new FixedAppDataLocation(Path.GetTempPath())),
                _installer,
                new FixedAppDataLocation(Path.GetTempPath()),
                _installerLog),
            _activity,
            _runnerLog);
        _staging.CreateFolder().Returns(_ => Path.Combine(Root, $"download{++_stagingCount}"));
        _installer.InstallAsync(Arg.Any<IModSource>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var source = call.Arg<IModSource>();
            _installed.Add(source);
            return new ModInstallResult(ModInstallStatus.Installed, "Folder", "Mod", TargetFolderReason.New, [], [], true, [], ["a warning"]);
        });
        Package("ModA");
    }

    private static QueueEntry Entry(string pattern = "Mod-*.zip", bool pinned = false, string tag = "v1.0") => new(
        new GitHubModSource("o", "r", pattern, tag, Published, false, pinned),
        "r",
        Published,
        FakeClock.DefaultStart,
        AssetName: "Mod-1.0.zip");

    private void Release(GitHubReleaseBuilder release) =>
        _client.GetReleaseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(GitHubReleaseLookup.Found(release.Repository("o/r").Build()));

    private static FoundModRoot Root_(string name) => new(
        Path.Combine(Root, "extracted", name),
        name,
        new ManifestReadResult(ManifestStatus.Valid, new ModManifest(name, [], []), null));

    private void Package(params string[] mods) =>
        _preparer.PrepareArchiveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call => new ImportPackage(
            Path.GetFileName(call.Arg<string>()),
            Path.Combine(Root, "extracted"),
            [.. mods.Select(Root_)],
            new ArchiveModSource("x.zip", "00", FakeClock.DefaultStart)));

    [Test]
    public async Task AcceptanceTestTwentyFive_TheEntryIsDownloadedExtractedAndInstalled_WithSourceGitHub()
    {
        _queue.With(Entry());
        var published = new DateTimeOffset(2026, 9, 1, 0, 0, 0, TimeSpan.Zero);
        Release(new GitHubReleaseBuilder().Tag("v2.0").PublishedAt(published).Assets("Mod-2.0.zip"));

        var result = await _runner.RunAsync();

        await Assert.That(result.Installed).IsEquivalentTo(["ModA"]);
        await Assert.That(result.Warnings).IsEquivalentTo(["a warning"]);
        await Assert.That(_queue.Entries).IsEmpty();
        var source = (GitHubReleaseModSource)_installed.Single();
        await Assert.That(source.Source).IsEqualTo(new GitHubModSource("o", "r", "Mod-*.zip", "v2.0", published, false, false));
        await Assert.That(source.IsOnlyModOfRelease).IsTrue();
        await _downloader.Received(1).DownloadAsync(
            new Uri("https://github.com/o/r/releases/download/v2.0/Mod-2.0.zip"),
            Path.Combine(Root, "download1", "Mod-2.0.zip"),
            Arg.Any<IProgress<GitHubDownloadProgress>?>(),
            Arg.Any<CancellationToken>());
        _ = _staging.Received(1).DeleteFolderAsync(Path.Combine(Root, "download1"));
        _ = _staging.Received(1).DeleteFolderAsync(Path.Combine(Root, "extracted"));
    }

    [Test]
    public async Task AcceptanceTestTwentyEight_APinnedEntry_ReadsItsOwnTag_AndStaysPinned()
    {
        _queue.With(Entry(pinned: true, tag: "v1.0"));
        Release(new GitHubReleaseBuilder().Tag("v1.0").Assets("Mod-1.0.zip"));

        _ = await _runner.RunAsync();

        await _client.Received(1).GetReleaseAsync("o", "r", "v1.0", false, Arg.Any<CancellationToken>());
        await Assert.That(((GitHubReleaseModSource)_installed.Single()).Source.Pinned).IsTrue();
    }

    [Test]
    public async Task AnUnpinnedEntry_ReadsTheLatestRelease()
    {
        _queue.With(Entry());
        Release(new GitHubReleaseBuilder().Assets("Mod-1.0.zip"));

        _ = await _runner.RunAsync();

        await _client.Received(1).GetReleaseAsync("o", "r", null, false, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task APatternMatchingSeveralArchives_AsksAgain_AndRemembersTheNewPattern()
    {
        _queue.With(Entry("Mod*.zip"));
        Release(new GitHubReleaseBuilder().Assets("Mod-2.0.zip", "ModExtras-2.0.zip"));
        _choices.ChooseAsset = candidates => candidates[1];

        _ = await _runner.RunAsync();

        await Assert.That(_choices.AssetQuestions.Count).IsEqualTo(1);
        await Assert.That(((GitHubReleaseModSource)_installed.Single()).Source.AssetPattern).IsEqualTo("ModExtras-*.zip");
    }

    [Test]
    public async Task ACancelledAssetChoice_LeavesTheEntryQueued()
    {
        _queue.With(Entry("Other-*.zip"));
        Release(new GitHubReleaseBuilder().Assets("Mod-2.0.zip", "Mod-2.0.tar.gz"));

        var result = await _runner.RunAsync();

        await Assert.That(result.Cancelled).IsEquivalentTo(["r"]);
        await Assert.That(_queue.Entries.Single().Error).IsNull();
        await _downloader.DidNotReceiveWithAnyArgs().DownloadAsync(default!, default!, default, default);
    }

    [Test]
    public async Task AcceptanceTestTwentySeven_ASourceArchiveWithoutManifest_FailsWithTheNeedsBuildingText()
    {
        _queue.With(Entry(GitHubAssetSelector.ZipballPattern));
        Release(new GitHubReleaseBuilder().Tag("v1"));
        _preparer.PrepareArchiveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ModImportException("No modmanifest.json found in r-v1.zip.", ModImportFailure.NoManifest));

        var result = await _runner.RunAsync();

        await Assert.That(result.Failures.Single().Error).IsEqualTo(GitHubReleasePackageFetcher.NeedsBuildingReason);
        await Assert.That(_queue.Entries.Single().Error).IsEqualTo(GitHubReleasePackageFetcher.NeedsBuildingReason);
        await _downloader.Received(1).DownloadAsync(
            new Uri("https://api.github.com/repos/o/r/zipball/v1"),
            Path.Combine(Root, "download1", "r-v1.zip"),
            Arg.Any<IProgress<GitHubDownloadProgress>?>(),
            Arg.Any<CancellationToken>());
        _ = _staging.Received(1).DeleteFolderAsync(Path.Combine(Root, "download1"));
    }

    [Test]
    public async Task ASourceArchiveThatFailsForAnotherReason_KeepsTheImportMessage()
    {
        _queue.With(Entry(GitHubAssetSelector.ZipballPattern));
        Release(new GitHubReleaseBuilder().Tag("v1"));
        _preparer.PrepareArchiveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ModImportException("No modmanifest.json found in r-v1.zip."));

        var result = await _runner.RunAsync();

        await Assert.That(result.Failures.Single().Error).IsEqualTo("No modmanifest.json found in r-v1.zip.");
    }

    [Test]
    public async Task AnArchiveWithoutManifest_KeepsTheImportMessage()
    {
        _queue.With(Entry());
        Release(new GitHubReleaseBuilder().Assets("Mod-1.0.zip"));
        _preparer.PrepareArchiveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ModImportException("No modmanifest.json found in Mod-1.0.zip."));

        var result = await _runner.RunAsync();

        await Assert.That(result.Failures.Single().Error).IsEqualTo("No modmanifest.json found in Mod-1.0.zip.");
    }

    [Test]
    public async Task AGitHubError_FailsTheEntry_AndTheOthersGoOn()
    {
        var other = new QueueEntry(new GitHubModSource("o2", "r2", "Mod-*.zip", "v1", Published, false), "r2", Published, FakeClock.DefaultStart);
        _queue.With(Entry(), other);
        _client.GetReleaseAsync("o", "r", Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(GitHubReleaseLookup.Failed(new GitHubApiError(GitHubApiErrorKind.RateLimited, "GitHub rate limit reached, try again after 14:05.")));
        _client.GetReleaseAsync("o2", "r2", Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(GitHubReleaseLookup.Found(new GitHubReleaseBuilder().Repository("o2/r2").Assets("Mod-1.0.zip").Build()));

        var result = await _runner.RunAsync();

        await Assert.That(result.Failures.Single()).IsEqualTo(new InstallFailure("r", "GitHub rate limit reached, try again after 14:05."));
        await Assert.That(result.Installed).IsEquivalentTo(["ModA"]);
        await Assert.That(_queue.Entries.Select(entry => entry.Key)).IsEquivalentTo(["GITHUB:O/R"]);
    }

    [Test]
    public async Task ADownloadFailure_FailsTheEntry_AndDeletesTheDownloadFolder()
    {
        _queue.With(Entry());
        Release(new GitHubReleaseBuilder().Assets("Mod-1.0.zip"));
        _downloader.DownloadAsync(Arg.Any<Uri>(), Arg.Any<string>(), Arg.Any<IProgress<GitHubDownloadProgress>?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new GitHubDownloadException("Couldn't download Mod-1.0.zip: HTTP 404."));

        var result = await _runner.RunAsync();

        await Assert.That(result.Failures.Single().Error).IsEqualTo("Couldn't download Mod-1.0.zip: HTTP 404.");
        _ = _staging.Received(1).DeleteFolderAsync(Path.Combine(Root, "download1"));
    }

    [Test]
    public async Task AModPack_InstallsTheChosenMods_WithoutReusingTheRepositorysFolder()
    {
        _queue.With(Entry());
        Release(new GitHubReleaseBuilder().Assets("Mod-1.0.zip"));
        Package("ModA", "ModB", "ModC");
        _choices.SelectMods = package => [package.Roots[0], package.Roots[2]];

        var result = await _runner.RunAsync();

        await Assert.That(result.Installed).IsEquivalentTo(["ModA", "ModC"]);
        await Assert.That(_choices.ModQuestions.Count).IsEqualTo(1);
        await Assert.That(_installed.Cast<GitHubReleaseModSource>().All(source => !source.IsOnlyModOfRelease)).IsTrue();
    }

    [Test]
    public async Task NoModChosen_LeavesTheEntryQueued_AndDeletesStaging()
    {
        _queue.With(Entry());
        Release(new GitHubReleaseBuilder().Assets("Mod-1.0.zip"));
        Package("ModA", "ModB");
        _choices.SelectMods = _ => [];

        var result = await _runner.RunAsync();

        await Assert.That(result.Cancelled).IsEquivalentTo(["r"]);
        await Assert.That(_queue.Entries.Count).IsEqualTo(1);
        _ = _staging.Received(1).DeleteFolderAsync(Path.Combine(Root, "extracted"));
    }

    [Test]
    public async Task AFailedInstall_KeepsTheEntryWithTheInstallersMessage()
    {
        _queue.With(Entry());
        Release(new GitHubReleaseBuilder().Assets("Mod-1.0.zip"));
        _installer.InstallAsync(Arg.Any<IModSource>(), Arg.Any<CancellationToken>()).ThrowsAsync(new ModInstallException("The mods folder is read-only."));

        var result = await _runner.RunAsync();

        await Assert.That(result.Failures.Single().Error).IsEqualTo("The mods folder is read-only.");
        await Assert.That(_queue.Entries.Single().Error).IsEqualTo("The mods folder is read-only.");
    }

    [Test]
    public async Task AFailedInstall_IsLoggedOnce_ByTheReleaseInstaller()
    {
        _queue.With(Entry());
        Release(new GitHubReleaseBuilder().Assets("Mod-1.0.zip"));
        _installer.InstallAsync(Arg.Any<IModSource>(), Arg.Any<CancellationToken>()).ThrowsAsync(new ModInstallException("The mods folder is read-only."));

        await _runner.RunAsync();

        var installerProblems = _installerLog.Collector.GetSnapshot().Where(record => record.Level >= LogLevel.Warning);
        var runnerProblems = _runnerLog.Collector.GetSnapshot().Where(record => record.Level >= LogLevel.Warning);
        await Assert.That(installerProblems.Single().Level).IsEqualTo(LogLevel.Error);
        await Assert.That(runnerProblems).IsEmpty();
    }

    [Test]
    public async Task WorkshopEntries_AreLeftToTheWorkshopRunner()
    {
        _queue.With(new QueueEntry(new WorkshopModSource(1), "One", null, FakeClock.DefaultStart));

        var result = await _runner.RunAsync();

        await Assert.That(result).IsEqualTo(QueueRunResult.Empty);
        await _client.DidNotReceiveWithAnyArgs().GetReleaseAsync(default!, default!, default, default, default);
    }

    [Test]
    public async Task DownloadProgress_IsReportedInPercent()
    {
        _queue.With(Entry());
        Release(new GitHubReleaseBuilder().Tag("v1.0").Assets("Mod-1.0.zip"));
        _downloader.DownloadAsync(Arg.Any<Uri>(), Arg.Any<string>(), Arg.Any<IProgress<GitHubDownloadProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var progress = call.Arg<IProgress<GitHubDownloadProgress>?>()!;
                progress.Report(new GitHubDownloadProgress(0, 200));
                progress.Report(new GitHubDownloadProgress(1, 200));
                progress.Report(new GitHubDownloadProgress(100, 200));
                return Task.CompletedTask;
            });
        var steps = new List<string>();

        _ = await _runner.RunAsync(new SynchronousProgress(steps.Add));

        await Assert.That(steps).Contains("Downloading o/r v1.0: 0 % (0 of 1 KB)");
        await Assert.That(steps).Contains("Downloading o/r v1.0: 50 % (1 of 1 KB)");
        await Assert.That(steps.Count(step => step.Contains(": 0 %", StringComparison.Ordinal))).IsEqualTo(1);
    }

    [Test]
    public async Task DownloadProgress_ShowsMegabytes_ForLargeFiles()
    {
        _queue.With(Entry());
        Release(new GitHubReleaseBuilder().Tag("v1.0").Assets("Mod-1.0.zip"));
        _downloader.DownloadAsync(Arg.Any<Uri>(), Arg.Any<string>(), Arg.Any<IProgress<GitHubDownloadProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                call.Arg<IProgress<GitHubDownloadProgress>?>()!.Report(new GitHubDownloadProgress(1_258_292, 3_145_728));
                return Task.CompletedTask;
            });
        var steps = new List<string>();

        _ = await _runner.RunAsync(new SynchronousProgress(steps.Add));

        await Assert.That(steps).Contains("Downloading o/r v1.0: 40 % (1.2 of 3.0 MB)");
    }

    [Test]
    public async Task DownloadProgress_WithoutASize_ShowsTheBytesReceived()
    {
        _queue.With(Entry());
        Release(new GitHubReleaseBuilder().Tag("v1.0").Assets("Mod-1.0.zip"));
        _downloader.DownloadAsync(Arg.Any<Uri>(), Arg.Any<string>(), Arg.Any<IProgress<GitHubDownloadProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var progress = call.Arg<IProgress<GitHubDownloadProgress>?>()!;
                progress.Report(new GitHubDownloadProgress(0, null));
                progress.Report(new GitHubDownloadProgress(2_621_440, null));
                progress.Report(new GitHubDownloadProgress(2_621_441, null));
                return Task.CompletedTask;
            });
        var steps = new List<string>();

        _ = await _runner.RunAsync(new SynchronousProgress(steps.Add));

        await Assert.That(steps).Contains("Downloading o/r v1.0");
        await Assert.That(steps.Count(step => step == "Downloading o/r v1.0: 2.5 MB")).IsEqualTo(1);
    }

    private sealed class SynchronousProgress : IProgress<string>
    {
        private readonly Action<string> _report;

        public SynchronousProgress(Action<string> report)
        {
            _report = report;
        }

        public void Report(string value) => _report(value);
    }
}