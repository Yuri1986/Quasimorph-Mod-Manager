using Microsoft.Extensions.Logging;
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
using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Tests.Common.GitHub.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.GitHub.WhenFetchingReleasePackage;

/// <summary>
/// One file of a release: chosen, downloaded, extracted and handed over, with both staging folders deleted.
/// </summary>
public class ForChoiceDownloadAndExtraction
{
    private static readonly GitHubModSource Source = new("owner", "repo", "Mod-*.zip", "v1", null, false);

    private readonly FakeFileSystem _fileSystem = new();
    private readonly IGitHubTargetChooser _chooser = Substitute.For<IGitHubTargetChooser>();
    private readonly IGitHubDownloader _downloader = Substitute.For<IGitHubDownloader>();
    private readonly IStagingArea _staging = Substitute.For<IStagingArea>();
    private readonly IImportPreparer _preparer = Substitute.For<IImportPreparer>();
    private readonly FakeLogger<GitHubReleasePackageFetcher> _log = new();
    private readonly GitHubReleasePackageFetcher _fetcher;
    private readonly GitHubRelease _release = new GitHubReleaseBuilder().Tag("v2").PublishedAt(FakeClock.DefaultStart).Assets("Mod-2.zip").Build();
    private readonly ImportPackage _package;

    public ForChoiceDownloadAndExtraction()
    {
        _package = new ImportPackage("Mod-2.zip", "extracted", [], new ArchiveModSource("Mod-2.zip", null, FakeClock.DefaultStart));
        _staging.CreateFolder().Returns("download");
        _preparer.PrepareArchiveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(_package);
        Choose(GitHubAssetChoice.Pattern("Mod-?.zip"));
        _fetcher = new GitHubReleasePackageFetcher(_chooser, _downloader, new GitHubDownloadProgressFactory(), _staging, _preparer, _fileSystem, _log);
    }

    private void Choose(GitHubAssetChoice choice) =>
        _chooser.ChooseAsync("owner/repo", "repo", _release, GitHubAssetChoice.Pattern("Mod-*.zip")).Returns(new GitHubTargetChoice(
            GitHubTargetChoiceStatus.Chosen,
            new GitHubDownloadTarget("Mod-2.zip", new Uri("https://example.invalid/Mod-2.zip"), choice),
            "Mod-2.zip"));

    private static Task<GitHubInstallOutcome> Installed(GitHubModSource recorded, ImportPackage package) =>
        Task.FromResult(new GitHubInstallOutcome(InstallOutcomeStatus.Installed, [recorded.AssetPattern, recorded.Tag], null, [], recorded.Tag, []));

    [Test]
    public async Task AChosenFile_IsHandedOver_WithTheSourceToRecord_AndBothFoldersAreDeleted()
    {
        GitHubModSource? recorded = null;
        ImportPackage? handed = null;

        var outcome = await _fetcher.FetchAndInstallAsync(
            Source,
            _release,
            null,
            (source, package) =>
            {
                recorded = source;
                handed = package;
                return Installed(source, package);
            },
            null,
            CancellationToken.None);

        await Assert.That(outcome.Status).IsEqualTo(InstallOutcomeStatus.Installed);
        await Assert.That(recorded).IsEqualTo(Source with { AssetPattern = "Mod-?.zip", Tag = "v2", PublishedAt = FakeClock.DefaultStart });
        await Assert.That(handed).IsSameReferenceAs(_package);
        await _downloader.Received(1).DownloadAsync(
            new Uri("https://example.invalid/Mod-2.zip"),
            _fileSystem.Path.Combine("download", "Mod-2.zip"),
            Arg.Any<IProgress<GitHubDownloadProgress>?>(),
            CancellationToken.None);
        await _staging.Received(1).DeleteFolderAsync("download");
        await _staging.Received(1).DeleteFolderAsync("extracted");
    }

    [Test]
    public async Task ACancelledChoice_IsCancelled_WithoutADownload()
    {
        _chooser.ChooseAsync("owner/repo", "repo", _release, GitHubAssetChoice.Pattern("Mod-*.zip"))
            .Returns(new GitHubTargetChoice(GitHubTargetChoiceStatus.NoAssetChosen, null, null));

        var outcome = await _fetcher.FetchAndInstallAsync(Source, _release, null, Installed, null, CancellationToken.None);

        await Assert.That(outcome.Status).IsEqualTo(InstallOutcomeStatus.Cancelled);
        await Assert.That(outcome.Tag).IsEqualTo("v2");
        _staging.DidNotReceive().CreateFolder();
    }

    [Test]
    public async Task AFailedDownload_IsLoggedOnce_AndFails_WithTheLabel()
    {
        _downloader.DownloadAsync(Arg.Any<Uri>(), Arg.Any<string>(), Arg.Any<IProgress<GitHubDownloadProgress>?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new GitHubDownloadException("The download failed."));

        var outcome = await _fetcher.FetchAndInstallAsync(Source, _release, "ModA", Installed, null, CancellationToken.None);

        await Assert.That(outcome.Status).IsEqualTo(InstallOutcomeStatus.Failed);
        await Assert.That(outcome.Error).IsEqualTo("ModA: The download failed.");
        await Assert.That(_log.Collector.GetSnapshot().Single(record => record.Level >= LogLevel.Warning).Level).IsEqualTo(LogLevel.Error);
        await _staging.Received(1).DeleteFolderAsync("download");
    }

    [Test]
    public async Task ASourceArchiveWithoutAManifest_NeedsBuilding()
    {
        Choose(GitHubAssetChoice.Zipball);
        _preparer.PrepareArchiveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ModImportException("No modmanifest.json.", ModImportFailure.NoManifest));

        var outcome = await _fetcher.FetchAndInstallAsync(Source, _release, null, Installed, null, CancellationToken.None);

        await Assert.That(outcome.Error).IsEqualTo(GitHubReleasePackageFetcher.NeedsBuildingReason);
    }

    [Test]
    public async Task AStagingFolderThatCannotBeCreated_IsLoggedOnce_AndFails_WithTheLabel()
    {
        _staging.CreateFolder().Throws(new IOException("The disk is full."));

        var outcome = await _fetcher.FetchAndInstallAsync(Source, _release, "ModA", Installed, null, CancellationToken.None);

        await Assert.That(outcome.Status).IsEqualTo(InstallOutcomeStatus.Failed);
        await Assert.That(outcome.Error).IsEqualTo("ModA: The disk is full.");
        await Assert.That(_log.Collector.GetSnapshot().Single(record => record.Level >= LogLevel.Warning).Level).IsEqualTo(LogLevel.Error);
        await _downloader.DidNotReceiveWithAnyArgs().DownloadAsync(default!, default!, default, default);
        await _staging.DidNotReceiveWithAnyArgs().DeleteFolderAsync(default!);
    }
}