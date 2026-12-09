using NSubstitute;

using QMM.Core.ModUpdates.Models;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.ModUpdates.WhenCheckingForUpdates;

public class ForWorkshopMods : CheckerTestBase
{
    [Test]
    public async Task AcceptanceTestSixteen_OnlyTheModWithAnOldBaseline_IsOutdated()
    {
        Items[1000001] = Baseline.AddDays(3);
        Items[1000002] = Baseline;
        var outdated = WorkshopMod(1000001, Baseline, "Outdated");
        var current = WorkshopMod(1000002, Baseline);

        var result = await Checker.CheckAsync([outdated, current]);

        await Assert.That(result.Updates.Select(update => update.Mod.Folder)).IsEquivalentTo([outdated.Folder]);
        var update = result.Updates.Single();
        await Assert.That(update.Title).IsEqualTo("Outdated");
        await Assert.That(update.Remote.UpdatedAt).IsEqualTo(Baseline.AddDays(3));
        await Assert.That(update.Remote.ChangeNotesUrl).IsEqualTo(new Uri("https://steamcommunity.com/sharedfiles/filedetails/changelog/1000001"));
        await Assert.That(result.Errors).IsEmpty();
    }

    [Test]
    public async Task EveryWorkshopMod_IsAskedForInOneBatchedCall()
    {
        Items[1000001] = Baseline;
        Items[1000002] = Baseline;

        _ = await Checker.CheckAsync([WorkshopMod(1000001, Baseline), WorkshopMod(1000002, Baseline)]);

        await Workshop.Received(1).GetDetailsAsync(
            Arg.Is<IEnumerable<ulong>>(ids => ids.SequenceEqual(new ulong[] { 1000001, 1000002 })),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AcceptanceTestSeventeen_UnknownBaselines_AreAskedForBans_ButNeverListed()
    {
        Items[1000001] = Baseline.AddDays(3);
        var mod = WorkshopMod(1000001, null);

        var result = await Checker.CheckAsync([mod, WorkshopMod(1000002, null)]);

        await Assert.That(result.Updates).IsEmpty();
        await Assert.That(result.Versions).IsEmpty();
        await Assert.That(result.Checked).IsEquivalentTo([mod.Folder, "1000002 Mod"]);
        await Workshop.Received(1).GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>());
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ABannedItem_IsBanned_WithSteamsReason_AndNotAnUpdate(bool knownBaseline)
    {
        Items[1000001] = Baseline.AddDays(3);
        Banned[1000001] = "Malware";
        var mod = WorkshopMod(1000001, knownBaseline ? Baseline : null);

        var result = await Checker.CheckAsync([mod]);

        await Assert.That(result.Versions[mod.Folder].Kind).IsEqualTo(RemoteModVersionKind.Banned);
        await Assert.That(result.Versions[mod.Folder].BanReason).IsEqualTo("Malware");
        await Assert.That(result.Updates).IsEmpty();
    }

    [Test]
    public async Task APinnedMod_IsRead_ButNeverListedAsAnUpdate()
    {
        Items[1000001] = Baseline.AddDays(3);
        var mod = WorkshopMod(1000001, Baseline, pinned: true);

        var result = await Checker.CheckAsync([mod]);

        await Assert.That(result.Updates).IsEmpty();
        await Assert.That(result.Versions[mod.Folder].Kind).IsEqualTo(RemoteModVersionKind.Available);
        await Assert.That(result.Versions[mod.Folder].UpdatedAt).IsEqualTo(Baseline.AddDays(3));
    }

    [Test]
    public async Task AnItemSteamNoLongerHas_IsRemovedFromWorkshop()
    {
        var mod = WorkshopMod(1000001, Baseline);

        var result = await Checker.CheckAsync([mod]);

        await Assert.That(result.Versions[mod.Folder]).IsEqualTo(RemoteModVersion.RemovedFromWorkshop);
        await Assert.That(result.Updates).IsEmpty();
    }

    [Test]
    public async Task AFailedCall_IsAnError_AndLeavesTheModsUnknown()
    {
        ApiError = new WorkshopApiError(WorkshopApiErrorKind.Network, "Couldn't reach Steam: offline");
        var mod = WorkshopMod(1000001, Baseline);

        var result = await Checker.CheckAsync([mod]);

        await Assert.That(result.Errors).IsEquivalentTo(["Couldn't reach Steam: offline"]);
        await Assert.That(result.Versions.ContainsKey(mod.Folder)).IsFalse();
        await Assert.That(result.Checked).IsEmpty();
    }

    [Test]
    public async Task ManualAndArchiveMods_AreNotChecked()
    {
        var result = await Checker.CheckAsync([Fixture.Mod("MCM", "Crynano_ModConfigMenu")]);

        await Assert.That(result.Versions).IsEmpty();
        await Workshop.DidNotReceive().GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>());
    }
}