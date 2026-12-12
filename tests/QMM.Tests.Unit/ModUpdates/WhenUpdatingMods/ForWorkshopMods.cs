using NSubstitute;

using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Core.WorkshopApi.Models;
using QMM.Tests.Common.ModUpdates.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenUpdatingMods;

public class ForWorkshopMods : WorkshopUpdaterTestBase
{
    private Task<InstalledMod> InstallWithOldBaselineAsync() =>
        InstallThroughTheQueueAsync(state => state with { TimeUpdated = OldBaseline });

    [Test]
    public async Task AcceptanceTestSeven_UpdateReinstallsTheMod_AndAConfigFileSurvives()
    {
        var mod = await InstallWithOldBaselineAsync();
        FileSystem.File.WriteAllText(ModFile(Folder, "config.txt"), "mine");
        Publish(Id, "Double Backpack Size", "DoubleBackpackSize", new Dictionary<string, string> { ["new.dll"] = "v2" });

        var result = await Updater.UpdateAsync([mod]);

        await Assert.That(result.Updated).IsEquivalentTo(["Double Backpack Size"]);
        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(FileSystem.File.ReadAllText(ModFile(Folder, "config.txt"))).IsEqualTo("mine");
        await Assert.That(FileSystem.File.Exists(ModFile(Folder, "new.dll"))).IsTrue();
        var state = (await Pipeline.StateStore.LoadAsync())[Folder];
        await Assert.That(state.TimeUpdated).IsEqualTo(Updated);
    }

    [Test]
    public async Task AcceptanceTestSeventeen_SyncGivesAnUnknownBaselineOne_InItsOwnFolder()
    {
        // Installed by hand with a Workshop-ID folder name: no state, so the baseline is unknown.
        Pipeline.InstallManually(Folder, "DoubleBackpackSize");
        Publish(Id, "Double Backpack Size", "DoubleBackpackSize");
        var mod = Fixture.Mod(Folder, "DoubleBackpackSize", new WorkshopModSource(Id));

        var result = await Updater.UpdateAsync([mod]);

        await Assert.That(result.Updated.Count).IsEqualTo(1);
        var state = (await Pipeline.StateStore.LoadAsync())[Folder];
        await Assert.That(state.TimeUpdated).IsEqualTo(Updated);
        await Assert.That(FileSystem.Directory.GetDirectories(Pipeline.ModsFolder).Length).IsEqualTo(1);
    }

    [Test]
    public async Task EachItem_GoesFromWaitingThroughDownloadingToUpdated()
    {
        var mod = await InstallWithOldBaselineAsync();
        Publish(Id, "Double Backpack Size", "DoubleBackpackSize");
        var items = new RecordingItemProgress();

        await Updater.UpdateAsync([mod], items: items);

        await Assert.That(items.StagesOf($"workshop:{Id}"))
            .IsEquivalentTo([ModUpdateItemStage.Waiting, ModUpdateItemStage.Downloading, ModUpdateItemStage.Updated]);
        await Assert.That(items.Reports.All(report => report.Kind == ModUpdateItemKind.Workshop)).IsTrue();
    }

    [Test]
    public async Task OnceTheFirstItemIsInstalled_TheOthersShowInstalling()
    {
        const ulong secondId = 3348894967;
        var mod = await InstallWithOldBaselineAsync();
        Publish(secondId, "Second Mod", "SecondMod");
        Queue.With(Entry(secondId));
        _ = await Runner.RunAsync();
        var second = Fixture.Mod("3348894967 Second Mod", "SecondMod", new WorkshopModSource(secondId));
        Publish(Id, "Double Backpack Size", "DoubleBackpackSize");
        Publish(secondId, "Second Mod", "SecondMod");
        var items = new RecordingItemProgress();

        await Updater.UpdateAsync([mod, second], items: items);

        var stages = new[] { items.StagesOf($"workshop:{Id}"), items.StagesOf($"workshop:{secondId}") };
        var installingThenUpdated = stages.Count(list =>
            list.SequenceEqual([ModUpdateItemStage.Waiting, ModUpdateItemStage.Downloading, ModUpdateItemStage.Installing, ModUpdateItemStage.Updated]));
        await Assert.That(installingThenUpdated).IsEqualTo(1);
        await Assert.That(stages.All(list => list[^1] == ModUpdateItemStage.Updated)).IsTrue();
    }

    [Test]
    public async Task WhenSteamsDetailsFail_EachItemIsReportedFailedWithTheReason()
    {
        var mod = await InstallWithOldBaselineAsync();
        ApiError = new WorkshopApiError(WorkshopApiErrorKind.Network, "Couldn't reach Steam: offline");
        var items = new RecordingItemProgress();

        await Updater.UpdateAsync([mod], items: items);

        await Assert.That(items.StagesOf($"workshop:{Id}")).IsEquivalentTo([ModUpdateItemStage.Waiting, ModUpdateItemStage.Failed]);
        await Assert.That(items.Reports[^1].Error).Contains("Couldn't reach Steam: offline");
    }

    [Test]
    public async Task WhenSteamsDetailsFail_NothingIsReinstalled_SoNoBaselineIsLost()
    {
        var mod = await InstallWithOldBaselineAsync();
        SteamCmd.ClearReceivedCalls();
        ApiError = new WorkshopApiError(WorkshopApiErrorKind.Network, "Couldn't reach Steam: offline");

        var result = await Updater.UpdateAsync([mod]);

        await Assert.That(result.Updated).IsEmpty();
        await Assert.That(result.Failures.Single().Error).Contains("Couldn't reach Steam: offline");
        await SteamCmd.DidNotReceive().DownloadAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>());
        await Assert.That((await Pipeline.StateStore.LoadAsync())[Folder].TimeUpdated).IsEqualTo(OldBaseline);
    }

    [Test]
    public async Task AnItemRemovedFromTheWorkshop_Fails_AndKeepsItsFolder()
    {
        var mod = Fixture.Mod("1000009 Gone", "Gone", new WorkshopModSource(1000009));

        var result = await Updater.UpdateAsync([mod]);

        await Assert.That(result.Failures.Single().Error).IsEqualTo(WorkshopModUpdater.RemovedReason);
        await SteamCmd.DidNotReceive().DownloadAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AnItemOfAnotherGame_Fails_WithTheQueuesWrongAppReason()
    {
        // Before the shared planner, a wrong-app item was reported as "removed from the Workshop".
        SetLookup(new WorkshopItemLookup(1000010, WorkshopItemStatus.WrongApp, null));
        var mod = Fixture.Mod("1000010 Other", "Other", new WorkshopModSource(1000010));

        var result = await Updater.UpdateAsync([mod]);

        await Assert.That(result.Failures.Single().Error).IsEqualTo($"It {WorkshopItemLookup.WrongAppReason}.");
        await SteamCmd.DidNotReceive().DownloadAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ManualAndArchiveMods_AreSkipped()
    {
        var result = await Updater.UpdateAsync([Fixture.Mod("MCM", "Crynano_ModConfigMenu")]);

        await Assert.That(result.Updated).IsEmpty();
        await Assert.That(result.Failures).IsEmpty();
        await Api.DidNotReceive().GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>());
    }
}