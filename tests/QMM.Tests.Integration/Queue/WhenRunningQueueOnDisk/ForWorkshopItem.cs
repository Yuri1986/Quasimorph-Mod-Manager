using System.IO.Abstractions;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.AppData.Models;
using QMM.Core.AppData.Services;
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
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Integration.Installation;

namespace QMM.Tests.Integration.Queue.WhenRunningQueueOnDisk;

/// <summary>
/// Spec test 5 without the game: a queued Workshop item goes from SteamCMD's folder into the mods folder on a real
/// disk, and <c>queue.json</c> follows.
/// </summary>
public class ForWorkshopItem : OnDiskInstallTestBase
{
    private const ulong Id = 3348894966;
    private static readonly DateTimeOffset Updated = new(2025, 6, 7, 8, 9, 10, TimeSpan.Zero);

    [Test]
    public async Task ItInstalls_LeavesTheQueue_AndDeletesSteamCmdsCopy()
    {
        var root = Path.GetDirectoryName(Pipeline.GameFolder)!;
        var steamCmd = Path.Combine(root, "steamcmd");
        var download = Path.Combine(steamCmd, "steamapps", "workshop", "content", "2059170", "3348894966");
        Pipeline.WriteMod(download, "DoubleBackpackSize", new Dictionary<string, string> { ["Data/items.json"] = "{}" });
        Pipeline.WriteModPrefs("""{ "Order": [], "Disabled": [] }""");
        Pipeline.Settings.CurrentValue.SteamCmdFolder = steamCmd;

        var paths = new AppDataPaths(FileSystem, new AppDataOptions(Path.Combine(root, "app-data")), new FixedAppDataLocation(root), new PathContainment(new FileSystem(), new FixedAppDataLocation(root)));
        using var queue = new DownloadQueue(
            new JsonFileStore<QueueDocument>(FileSystem, Pipeline.Clock, new AtomicFileWriter(FileSystem), new FreePathFinder(FileSystem), [], NullLogger<JsonFileStore<QueueDocument>>.Instance), paths, NullLogger<DownloadQueue>.Instance);
        await queue.AddAsync([new QueueEntry(new WorkshopModSource(Id), "Double Backpack Size", Updated, Updated)]);
        await Assert.That(File.Exists(paths.QueueFile)).IsTrue();

        var api = Substitute.For<IWorkshopApiClient>();
        api.GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>()).Returns(
            new WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>(
                [new WorkshopItemLookup(Id, WorkshopItemStatus.Ok, new WorkshopItemDetails(Id, "Double Backpack Size", Updated))]));
        var steamCmdClient = Substitute.For<ISteamCmdClient>();
        steamCmdClient.DownloadAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns(new SteamCmdDownloadResult([new SteamCmdItemDownloaded(Id, download)], null));
        var runner = new DownloadQueueRunner(
            queue,
            api,
            new WorkshopInstallPlanner(),
            new WorkshopItemsInstaller(
                steamCmdClient,
                new WorkshopModSourceFactory(FileSystem, new PathContainment(FileSystem, Pipeline.Location), new FolderNameSanitizer(), Pipeline.Settings),
                Pipeline.Installer,
                NullLogger<WorkshopItemsInstaller>.Instance),
            Pipeline.StateStore,
            new QueueActivity(),
            NullLogger<DownloadQueueRunner>.Instance);

        var result = await runner.RunAsync();

        await Assert.That(result.Installed).IsEquivalentTo(["Double Backpack Size"]);
        await Assert.That(File.Exists(ModFile("3348894966 Double Backpack Size", Path.Combine("Data", "items.json")))).IsTrue();
        await Assert.That(Directory.Exists(download)).IsFalse();
        await Assert.That(await File.ReadAllTextAsync(Pipeline.ModPrefsFile)).Contains("DoubleBackpackSize");

        using var restarted = new DownloadQueue(
            new JsonFileStore<QueueDocument>(FileSystem, Pipeline.Clock, new AtomicFileWriter(FileSystem), new FreePathFinder(FileSystem), [], NullLogger<JsonFileStore<QueueDocument>>.Instance), paths, NullLogger<DownloadQueue>.Instance);
        await restarted.LoadAsync();
        await Assert.That(restarted.Entries).IsEmpty();
    }
}