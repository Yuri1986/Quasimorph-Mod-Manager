using NSubstitute;

using QMM.Core.Library.Models;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.Queue.WhenRunningQueue;

public class ForFailures : QueueRunnerTestBase
{
    [Test]
    public async Task AFailedDownload_StaysInTheQueue_WithSteamCmdsError_AndOthersInstall()
    {
        Publish(1000001, "One", "One");
        SetLookup(new WorkshopItemLookup(
            1000002, WorkshopItemStatus.Ok, new WorkshopItemDetails(1000002, "Two", Updated), 2059170));
        Queue.With(Entry(1000001), Entry(1000002));

        var result = await Runner.RunAsync();

        await Assert.That(result.Installed).IsEquivalentTo(["One"]);
        await Assert.That(result.Failures.Single().Title).IsEqualTo("Two");
        await Assert.That(Queue.Entries.Single().Error).Contains("Download item 1000002 failed");
    }

    [Test]
    public async Task AnItemSteamNoLongerHas_OrOfAnotherGame_FailsWithoutDownloading()
    {
        SetLookup(new WorkshopItemLookup(1000003, WorkshopItemStatus.WrongApp, null, 294100));
        Queue.With(Entry(1000001, "Gone"), Entry(1000003, "Other game"));

        var result = await Runner.RunAsync();

        await Assert.That(result.Failures.Select(failure => failure.Error)).IsEquivalentTo(
            [$"It {WorkshopItemLookup.UnavailableReason}.", $"It {WorkshopItemLookup.WrongAppReason}."]);
        await Assert.That(Queue.Entries.All(entry => entry.Error is not null)).IsTrue();
        await SteamCmd.DidNotReceive().DownloadAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AnItemBannedSinceItWasQueued_FailsWithoutDownloading()
    {
        SetLookup(new WorkshopItemLookup(
            1000004, WorkshopItemStatus.Banned, new WorkshopItemDetails(1000004, "Bad", Updated), 2059170));
        Queue.With(Entry(1000004, "Bad"));

        var result = await Runner.RunAsync();

        await Assert.That(result.Failures.Single().Error).IsEqualTo("It is banned on the Workshop.");
        await SteamCmd.DidNotReceive().DownloadAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task WhenSteamCantBeAsked_TheItemInstallsAsItsId_WithAnUnknownBaseline()
    {
        Publish(3348894966, "Double Backpack Size", "DoubleBackpackSize");
        ApiError = new WorkshopApiError(WorkshopApiErrorKind.Timeout, "timed out");
        Queue.With(Entry(3348894966, "Double Backpack Size"));

        var result = await Runner.RunAsync();

        var state = (await Pipeline.StateStore.LoadAsync())["3348894966"];
        await Assert.That(state.TimeUpdated).IsNull();
        await Assert.That(state.Source).IsEqualTo(new WorkshopModSource(3348894966));
        await Assert.That(result.Warnings.Any(warning => warning.Contains("timed out", StringComparison.Ordinal))).IsTrue();
    }

    [Test]
    public async Task AModWithoutManifest_Fails_AndItsDownloadIsDeleted()
    {
        Publish(3348894966, "Double Backpack Size", "DoubleBackpackSize");
        FileSystem.File.Delete(FileSystem.Path.Combine(DownloadPath(3348894966), "modmanifest.json"));
        Queue.With(Entry(3348894966));

        var result = await Runner.RunAsync();

        await Assert.That(result.Failures.Single().Error).Contains("modmanifest.json");
        await Assert.That(Queue.Entries.Single().Error).IsNotNull();
        await Assert.That(FileSystem.Directory.Exists(DownloadPath(3348894966))).IsFalse();
    }
}