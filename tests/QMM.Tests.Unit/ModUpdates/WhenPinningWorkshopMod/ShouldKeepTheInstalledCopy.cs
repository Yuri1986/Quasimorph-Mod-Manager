using NSubstitute;

using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.ModUpdates.WhenPinningWorkshopMod;

/// <summary>
/// A pinned Workshop mod keeps its copy: neither an update nor the download queue replaces it.
/// </summary>
public class ShouldKeepTheInstalledCopy : WorkshopUpdaterTestBase
{
    // Installs the item through the queue, ages its baseline and pins it, then publishes a newer version.
    private async Task<InstalledMod> InstallPinnedAsync()
    {
        var mod = await InstallThroughTheQueueAsync(state =>
            state with { Source = new WorkshopModSource(Id, Pinned: true), TimeUpdated = OldBaseline });
        Publish(Id, "Double Backpack Size", "DoubleBackpackSize", new Dictionary<string, string> { ["new.dll"] = "v2" });
        SteamCmd.ClearReceivedCalls();
        Api.ClearReceivedCalls();
        return mod;
    }

    [Test]
    public async Task AnUpdate_SkipsIt()
    {
        var mod = await InstallPinnedAsync();

        var result = await Updater.UpdateAsync([mod]);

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