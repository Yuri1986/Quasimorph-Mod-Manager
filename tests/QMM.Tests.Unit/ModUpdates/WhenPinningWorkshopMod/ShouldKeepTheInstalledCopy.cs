using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Unit.Queue;

namespace QMM.Tests.Unit.ModUpdates.WhenPinningWorkshopMod;

/// <summary>
/// A pinned Workshop mod keeps its copy: neither an update nor the download queue replaces it.
/// </summary>
public class ShouldKeepTheInstalledCopy : QueueRunnerTestBase
{
    private const ulong Id = 3348894966;
    private const string Folder = "3348894966 Double Backpack Size";
    private static readonly DateTimeOffset OldBaseline = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly LibraryFixture _fixture = new();
    private readonly ModUpdater _updater;

    public ShouldKeepTheInstalledCopy()
    {
        _updater = new ModUpdater(
            Api,
            new WorkshopInstallPlanner(),
            new WorkshopItemsInstaller(
                SteamCmd,
                new WorkshopModSourceFactory(FileSystem, new FolderNameSanitizer(), Pipeline.Settings),
                Pipeline.Installer,
                NullLogger<WorkshopItemsInstaller>.Instance),
            Substitute.For<IGitHubReleaseInstaller>(),
            NullLogger<ModUpdater>.Instance);
    }

    // Installs the item through the queue, ages its baseline and pins it, then publishes a newer version.
    private async Task<InstalledMod> InstallPinnedAsync()
    {
        Publish(Id, "Double Backpack Size", "DoubleBackpackSize");
        Queue.With(Entry(Id));
        _ = await Runner.RunAsync();
        var state = (await Pipeline.StateStore.LoadAsync())[Folder];
        var pinned = state with { Source = new WorkshopModSource(Id, Pinned: true), TimeUpdated = OldBaseline };
        await Pipeline.StateStore.SetAsync(pinned);
        Publish(Id, "Double Backpack Size", "DoubleBackpackSize", new Dictionary<string, string> { ["new.dll"] = "v2" });
        SteamCmd.ClearReceivedCalls();
        Api.ClearReceivedCalls();
        return _fixture.Mod(Folder, "DoubleBackpackSize", pinned.Source, state: pinned);
    }

    [Test]
    public async Task AnUpdate_SkipsIt()
    {
        var mod = await InstallPinnedAsync();

        var result = await _updater.UpdateAsync([mod]);

        await Assert.That(result.Updated).IsEmpty();
        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(FileSystem.File.Exists(ModFile(Folder, "new.dll"))).IsFalse();
        await SteamCmd.DidNotReceiveWithAnyArgs().DownloadAsync(default!, default, default);
        var state = (await Pipeline.StateStore.LoadAsync())[Folder];
        await Assert.That(state.TimeUpdated).IsEqualTo(OldBaseline);
        await Assert.That(state.Source).IsEqualTo(new WorkshopModSource(Id, Pinned: true));
    }

    [Test]
    public async Task TheQueue_DropsItsEntryWithAWarning_AndInstallsTheOthers()
    {
        _ = await InstallPinnedAsync();
        Publish(1000002, "Two", "Two");
        Queue.With(Entry(Id, "Double Backpack Size"), Entry(1000002));

        var result = await Runner.RunAsync();

        await Assert.That(result.Installed).IsEquivalentTo(["Two"]);
        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(result.Warnings.Single()).Contains("Double Backpack Size is pinned");
        await Assert.That(Queue.Entries).IsEmpty();
        await Assert.That(FileSystem.File.Exists(ModFile(Folder, "new.dll"))).IsFalse();
        await SteamCmd.Received(1).DownloadAsync(
            Arg.Is<IEnumerable<ulong>>(ids => ids.SequenceEqual(new ulong[] { 1000002 })),
            Arg.Any<IProgress<string>?>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AQueueOfOnlyPinnedItems_DownloadsNothing()
    {
        _ = await InstallPinnedAsync();
        Queue.With(Entry(Id, "Double Backpack Size"));

        var result = await Runner.RunAsync();

        await Assert.That(result.Installed).IsEmpty();
        await Assert.That(result.Warnings.Count).IsEqualTo(1);
        await Assert.That(Queue.Entries).IsEmpty();
        await SteamCmd.DidNotReceiveWithAnyArgs().DownloadAsync(default!, default, default);
        await Api.DidNotReceiveWithAnyArgs().GetDetailsAsync(default!, default);
    }
}