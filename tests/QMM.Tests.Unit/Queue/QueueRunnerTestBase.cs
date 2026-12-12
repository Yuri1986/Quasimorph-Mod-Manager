using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;
using QMM.Core.Storage.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.Common.Time.Services;
using QMM.Tests.Unit.Installation;

namespace QMM.Tests.Unit.Queue;

/// <summary>
/// The real queue runner and install pipeline on an in-memory file system, with a scripted Steam API and a SteamCMD
/// that "downloads" the folders a test staged under <c>&lt;steamcmd&gt;/steamapps/workshop/content/2059170</c>.
/// </summary>
public abstract class QueueRunnerTestBase : InstallTestBase
{
    protected static readonly DateTimeOffset Updated = new(2025, 6, 7, 8, 9, 10, TimeSpan.Zero);

    private readonly Dictionary<ulong, WorkshopItemLookup> _details = [];

    protected QueueRunnerTestBase()
    {
        SteamCmdFolder = FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "qmm-install", "steamcmd");
        Pipeline.Settings.CurrentValue.SteamCmdFolder = SteamCmdFolder;
        Api.GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>()).Returns(call =>
            ApiError is { } error
                ? new WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>(error)
                : new WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>(
                    [.. call.Arg<IEnumerable<ulong>>().Distinct().Select(id => _details.TryGetValue(id, out var lookup)
                        ? lookup
                        : new WorkshopItemLookup(id, WorkshopItemStatus.Unavailable, null))]));
        SteamCmd.DownloadAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>()).Returns(call =>
            new SteamCmdDownloadResult(
                [.. call.Arg<IEnumerable<ulong>>().Select(id => FileSystem.Directory.Exists(DownloadPath(id))
                    ? (SteamCmdItemResult)new SteamCmdItemDownloaded(id, DownloadPath(id))
                    : new SteamCmdItemFailed(id, $"ERROR! Download item {id} failed (Failure)."))],
                null));
        Runner = new DownloadQueueRunner(
            Queue,
            Api,
            new WorkshopInstallPlanner(),
            new WorkshopItemsInstaller(
                SteamCmd,
                new WorkshopModSourceFactory(FileSystem, new PathContainment(FileSystem, Pipeline.Location), new FolderNameSanitizer(), Pipeline.Settings),
                Pipeline.Installer,
                NullLogger<WorkshopItemsInstaller>.Instance),
            Pipeline.StateStore,
            Activity,
            RunnerLog);
    }

    /// <summary>
    /// What the runner marks as downloading.
    /// </summary>
    protected QueueActivity Activity { get; } = new();

    /// <summary>
    /// What the runner logged.
    /// </summary>
    protected FakeLogger<DownloadQueueRunner> RunnerLog { get; } = new();

    protected string SteamCmdFolder { get; }

    protected FakeDownloadQueue Queue { get; } = new();

    protected IWorkshopApiClient Api { get; } = Substitute.For<IWorkshopApiClient>();

    protected ISteamCmdClient SteamCmd { get; } = Substitute.For<ISteamCmdClient>();

    protected DownloadQueueRunner Runner { get; }

    /// <summary>
    /// Set to make every details call fail.
    /// </summary>
    protected WorkshopApiError? ApiError { get; set; }

    protected string DownloadPath(ulong id) =>
        FileSystem.Path.Combine(SteamCmdFolder, "steamapps", "workshop", "content", "2059170", id.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>
    /// Queues item <paramref name="id" />, publishes it on the fake Workshop with <paramref name="title" />, and stages
    /// its download with a manifest for <paramref name="uniqueModName" />.
    /// </summary>
    protected void Publish(ulong id, string title, string uniqueModName, IReadOnlyDictionary<string, string>? files = null, params string[] dependencies)
    {
        _details[id] = new WorkshopItemLookup(
            id,
            WorkshopItemStatus.Ok,
            new WorkshopItemDetails(id, title, Updated));
        Pipeline.WriteMod(DownloadPath(id), uniqueModName, files, dependencies);
    }

    protected void SetLookup(WorkshopItemLookup lookup) => _details[lookup.Id] = lookup;

    protected static QueueEntry Entry(ulong id, string title = "") =>
        new(new WorkshopModSource(id), title, null, FakeClock.DefaultStart);
}