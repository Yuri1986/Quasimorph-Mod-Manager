using System.Net;
using System.Text;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.AppData.Models;
using QMM.Core.AppData.Services;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.Storage.Services;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Archives.Services;
using QMM.Tests.Common.GitHub.Services;
using QMM.Tests.Common.Http.Services;
using QMM.Tests.Common.Import.Services;
using QMM.Tests.Integration.Installation;

namespace QMM.Tests.Integration.GitHub.WhenRunningGitHubQueueOnDisk;

/// <summary>
/// Spec tests 25–28 (install part) without the game: a recorded GitHub answer and a local archive served by a stub
/// handler go through the real client, downloader, preparer and installer onto a real disk.
/// </summary>
public sealed class ForAcceptanceTests : OnDiskInstallTestBase
{
    private const string LatestUrl = "https://api.github.com/repos/NBKRedSpy/QM_SortToTabs/releases/latest";
    private const string AssetUrl = "https://github.com/NBKRedSpy/QM_SortToTabs/releases/download/v1.5.2/QM_SortToTabs.zip";

    private readonly Dictionary<string, Func<HttpRequestMessage, HttpResponseMessage>> _answers = new(StringComparer.Ordinal);
    private readonly ScriptedGitHubChoices _choices = new();
    private readonly FakeGitHubTokenStore _token = new();

    private ImportFixture Import => field ??= new ImportFixture(FileSystem, Path.GetDirectoryName(Pipeline.GameFolder)!);

    private StubHttpMessageHandler Handler => field ??= new StubHttpMessageHandler(request =>
        _answers.TryGetValue(request.RequestUri!.AbsoluteUri, out var answer) ? answer(request) : new HttpResponseMessage(HttpStatusCode.NotFound));

    private static string Fixture(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "GitHub", name));

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static HttpResponseMessage Bytes(byte[] body) => new(HttpStatusCode.OK) { Content = new ByteArrayContent(body) };

    private GitHubReleaseClient Client => field ??= new GitHubReleaseClient(
        new HttpRequestTimeout(new StubHttpClientFactory(Handler), TimeProvider.System),
        new InMemoryGitHubResponseCache(),
        _token,
        new GitHubApiOptions(),
        NullLogger<GitHubReleaseClient>.Instance);

    private GitHubReleaseInstaller CreateInstaller() => new(
        Client,
        _choices,
        new GitHubReleasePackageFetcher(
            new GitHubTargetChooser(new GitHubAssetSelector(new ArchiveExtractorBuilder().Build()), _choices),
            new GitHubDownloader(new HttpRequestTimeout(new StubHttpClientFactory(Handler), TimeProvider.System), FileSystem, new LimitedStreamCopier(FileSystem), _token, new GitHubApiOptions(), Import.Limits, NullLogger<GitHubDownloader>.Instance),
            Import.Staging,
            Import.Preparer,
            FileSystem,
            NullLogger<GitHubReleasePackageFetcher>.Instance),
        new GitHubInstallPlanner(Pipeline.Location),
        Pipeline.Installer,
        Pipeline.Location,
        NullLogger<GitHubReleaseInstaller>.Instance);

    private (GitHubQueueRunner Runner, DownloadQueue Queue) CreateRunner()
    {
        var root = Path.GetDirectoryName(Pipeline.GameFolder)!;
        var paths = new AppDataPaths(new AppDataOptions(Path.Combine(root, "app-data")), new FixedAppDataLocation(root));
        var queue = new DownloadQueue(new JsonFileStore<QueueDocument>(FileSystem, Pipeline.Clock, new AtomicFileWriter(FileSystem), new FreePathFinder(FileSystem), [], NullLogger<JsonFileStore<QueueDocument>>.Instance), paths, NullLogger<DownloadQueue>.Instance);
        var runner = new GitHubQueueRunner(queue, CreateInstaller(), NullLogger<GitHubQueueRunner>.Instance);
        return (runner, queue);
    }

    private static QueueEntry Entry(string pattern = "QM_SortToTabs.zip", bool pinned = false) => new(
        new GitHubModSource("NBKRedSpy", "QM_SortToTabs", pattern, "v1.5.2", null, false, pinned),
        "QM_SortToTabs",
        null,
        DateTimeOffset.UnixEpoch);

    [Test]
    public async Task Test25_TheQueuedRepository_InstallsWithSourceGitHub_AndLeavesTheQueue()
    {
        _answers[LatestUrl] = _ => Json(Fixture("NBKRedSpy_QM_SortToTabs_latest.json"));
        var zip = new TestArchive().Mod("QM_SortToTabs", "NBKRedSpy_SortToTabs").File("QM_SortToTabs/QM_SortToTabs.dll", "dll").ToZip();
        _answers[AssetUrl] = _ => Bytes(zip);
        Pipeline.WriteModPrefs("""{ "Order": [], "Disabled": [] }""");
        var (runner, queue) = CreateRunner();
        using (queue)
        {
            await queue.AddAsync([Entry()]);

            var result = await runner.RunAsync();

            await Assert.That(result.Failures).IsEmpty();
            await Assert.That(result.Installed).IsEquivalentTo(["NBKRedSpy_SortToTabs"]);
            await Assert.That(queue.Entries).IsEmpty();
        }

        await Assert.That(ModsFolderEntries()).IsEquivalentTo(["NBKRedSpy_SortToTabs"]);
        await Assert.That(File.ReadAllText(ModFile("NBKRedSpy_SortToTabs", "QM_SortToTabs.dll"))).IsEqualTo("dll");
        var source = (GitHubModSource)(await Pipeline.StateStore.LoadAsync())["NBKRedSpy_SortToTabs"].Source;
        await Assert.That(source.Owner).IsEqualTo("NBKRedSpy");
        await Assert.That(source.Tag).IsEqualTo("v1.5.2");
        await Assert.That(source.AssetPattern).IsEqualTo("QM_SortToTabs.zip");
        await Assert.That(source.PublishedAt).IsEqualTo(new DateTimeOffset(2026, 8, 29, 20, 57, 54, TimeSpan.Zero));
        await Assert.That(source.Pinned).IsFalse();
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
        await Assert.That(Handler.Requests.Single(request => request.RequestUri!.AbsoluteUri == AssetUrl).Headers.Authorization).IsNull();
    }

    [Test]
    public async Task Test25_AnUpdate_ReusesTheRepositorysFolder_EvenAfterTheModWasRenamed()
    {
        _answers[LatestUrl] = _ => Json(Fixture("NBKRedSpy_QM_SortToTabs_latest.json"));
        _answers[AssetUrl] = _ => Bytes(new TestArchive().Mod("QM_SortToTabs", "NBKRedSpy_SortToTabs").ToZip());
        var (runner, queue) = CreateRunner();
        using (queue)
        {
            await queue.AddAsync([Entry()]);
            _ = await runner.RunAsync();
            _answers[AssetUrl] = _ => Bytes(new TestArchive().Mod("QM_SortToTabs", "NBKRedSpy_SortToTabs").File("QM_SortToTabs/new.txt", "new").ToZip());
            await queue.AddAsync([Entry()]);

            var result = await runner.RunAsync();

            await Assert.That(result.Failures).IsEmpty();
        }

        await Assert.That(ModsFolderEntries()).IsEquivalentTo(["NBKRedSpy_SortToTabs"]);
        await Assert.That(File.Exists(ModFile("NBKRedSpy_SortToTabs", "new.txt"))).IsTrue();
    }

    [Test]
    public async Task Test25_AnOlderRecordedRelease_IsOfferedAsAnUpdate_AndTheUpdateRecordsTheNewOne()
    {
        _answers[LatestUrl] = _ => Json(Fixture("NBKRedSpy_QM_SortToTabs_latest.json"));
        _answers[AssetUrl] = _ => Bytes(new TestArchive().Mod("QM_SortToTabs", "NBKRedSpy_SortToTabs").ToZip());
        var (runner, queue) = CreateRunner();
        using (queue)
        {
            await queue.AddAsync([Entry()]);
            _ = await runner.RunAsync();
        }

        // Acceptance test 25 edits the stored release back by hand; an update needs a different tag too.
        var state = (await Pipeline.StateStore.LoadAsync())["NBKRedSpy_SortToTabs"];
        var old = (GitHubModSource)state.Source with { Tag = "v1.5.1", PublishedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) };
        await Pipeline.StateStore.SetAsync(state with { Source = old });
        var mods = await Pipeline.Scanner.ScanAsync(Pipeline.ModsFolder);

        var check = await new ModUpdateChecker(
            Substitute.For<IWorkshopApiClient>(),
            Client,
            new ModVersionComparer(),
            Substitute.For<IGitHubRateLimitPrompt>(),
            new WorkshopUrls(new QueryStringReader()),
            NullLogger<ModUpdateChecker>.Instance).CheckAsync(mods);

        var update = check.Updates.Single();
        await Assert.That(update.Mod.Folder).IsEqualTo("NBKRedSpy_SortToTabs");
        await Assert.That(update.Remote.Tag).IsEqualTo("v1.5.2");
        await Assert.That(check.Errors).IsEmpty();

        var result = await new ModUpdater(
            Substitute.For<IWorkshopApiClient>(),
            new WorkshopInstallPlanner(),
            Substitute.For<IWorkshopItemsInstaller>(),
            CreateInstaller(),
            NullLogger<ModUpdater>.Instance).UpdateAsync([update.Mod]);

        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(ModsFolderEntries()).IsEquivalentTo(["NBKRedSpy_SortToTabs"]);
        var source = (GitHubModSource)(await Pipeline.StateStore.LoadAsync())["NBKRedSpy_SortToTabs"].Source;
        await Assert.That(source.Tag).IsEqualTo("v1.5.2");
        await Assert.That(source.PublishedAt).IsEqualTo(new DateTimeOffset(2026, 8, 29, 20, 57, 54, TimeSpan.Zero));
    }

    [Test]
    public async Task Test28_APinnedInstall_IsNotOfferedUpdates()
    {
        var mod = new QMM.Tests.Common.Library.Services.LibraryFixture().Mod(
            "NBKRedSpy_SortToTabs",
            "NBKRedSpy_SortToTabs",
            new GitHubModSource("NBKRedSpy", "QM_SortToTabs", "QM_SortToTabs.zip", "v1.0.0", DateTimeOffset.UnixEpoch, false, true));

        var check = await new ModUpdateChecker(
            Substitute.For<IWorkshopApiClient>(),
            Client,
            new ModVersionComparer(),
            Substitute.For<IGitHubRateLimitPrompt>(),
            new WorkshopUrls(new QueryStringReader()),
            NullLogger<ModUpdateChecker>.Instance).CheckAsync([mod]);

        await Assert.That(check.Updates).IsEmpty();
        await Assert.That(Handler.Requests).IsEmpty();
    }

    [Test]
    public async Task Test27_ASourceArchiveOfSourceCode_FailsWithTheNeedsBuildingText_AndStagingIsCleanedUp()
    {
        const string zipball = "https://api.github.com/repos/NBKRedSpy/QM_SortToTabs/zipball/v1.5.2";
        _answers[LatestUrl] = _ => Json(new GitHubReleaseBuilder().Repository("NBKRedSpy/QM_SortToTabs").Tag("v1.5.2").ToJson());
        _answers[zipball] = _ => Bytes(new TestArchive().File("NBKRedSpy-QM_SortToTabs-abc123/src/Plugin.cs", "class Plugin {}").ToZip());
        _token.Token = "ghp_secret";
        var (runner, queue) = CreateRunner();
        using (queue)
        {
            await queue.AddAsync([Entry(GitHubAssetSelector.ZipballPattern)]);

            var result = await runner.RunAsync();

            await Assert.That(result.Failures.Single().Error).IsEqualTo(GitHubReleasePackageFetcher.NeedsBuildingReason);
            await Assert.That(queue.Entries.Single().Error).IsEqualTo(GitHubReleasePackageFetcher.NeedsBuildingReason);
        }

        await Assert.That(ModsFolderEntries()).IsEmpty();
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
        // The source archive comes from the API host, so it gets the token.
        await Assert.That(Handler.Requests.Single(request => request.RequestUri!.AbsoluteUri == zipball).Headers.Authorization!.Parameter)
            .IsEqualTo("ghp_secret");
    }

    [Test]
    public async Task Test28_APinnedInstall_IsRecordedAsPinned()
    {
        const string tagUrl = "https://api.github.com/repos/NBKRedSpy/QM_SortToTabs/releases/tags/v1.5.2";
        _answers[tagUrl] = _ => Json(Fixture("NBKRedSpy_QM_SortToTabs_latest.json"));
        _answers[AssetUrl] = _ => Bytes(new TestArchive().Mod("QM_SortToTabs", "NBKRedSpy_SortToTabs").ToZip());
        var (runner, queue) = CreateRunner();
        using (queue)
        {
            await queue.AddAsync([Entry(pinned: true)]);

            _ = await runner.RunAsync();
        }

        var source = (GitHubModSource)(await Pipeline.StateStore.LoadAsync())["NBKRedSpy_SortToTabs"].Source;
        await Assert.That(source.Pinned).IsTrue();
        await Assert.That(source.Tag).IsEqualTo("v1.5.2");
    }

    [Test]
    public async Task ADownloadOverTheSizeCap_FailsWithoutWritingTheMod()
    {
        _answers[LatestUrl] = _ => Json(Fixture("NBKRedSpy_QM_SortToTabs_latest.json"));
        _answers[AssetUrl] = _ => Bytes(new byte[2048]);
        var import = new ImportFixture(FileSystem, Path.GetDirectoryName(Pipeline.GameFolder)!, new Core.Archives.Models.ArchiveLimits(1024, 10));
        var http = new StubHttpClientFactory(Handler);
        var downloader = new GitHubDownloader(new HttpRequestTimeout(http, TimeProvider.System), FileSystem, new LimitedStreamCopier(FileSystem), _token, new GitHubApiOptions(), import.Limits, NullLogger<GitHubDownloader>.Instance);
        var file = Path.Combine(import.Root, "big.zip");

        var exception = await Assert.ThrowsAsync<Core.GitHub.Exceptions.GitHubDownloadException>(
            () => downloader.DownloadAsync(new Uri(AssetUrl), file, null, CancellationToken.None));

        await Assert.That(exception!.Message).IsEqualTo($"big.zip is larger than {import.Limits.MaxTotalSizeText}, so it wasn't downloaded.");
        await Assert.That(File.Exists(file)).IsFalse();
    }
}