using NSubstitute;

using QMM.App.Dialogs.Models;
using QMM.App.ModUpdates.Services;
using QMM.App.Operations.Models;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Core.Operations.Models;

namespace QMM.Tests.Unit.ModUpdates.WhenRunningUpdateCommands;

public class ForMenuCommands : WorkflowTestBase
{
    [Test]
    public async Task AcceptanceTestEighteen_AFailedCheckFromTheMenu_ShowsAnErrorDialog()
    {
        CheckResult = Failed("Couldn't reach Steam: offline");

        await Workflow.CheckAsync();

        var dialog = Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Title).IsEqualTo(ModUpdateCheck.CheckFailedTitle);
        await Assert.That(dialog.Message).Contains("Couldn't reach Steam: offline");
        await Assert.That(Notes.Notes).IsEmpty();
    }

    [Test]
    public async Task NothingOutdated_SaysAllModsAreUpToDate()
    {
        await Workflow.CheckAsync();

        await Assert.That(Dialogs.Shown.Single().Message).IsEqualTo(ModUpdateWorkflow.UpToDateMessage);
        await Assert.That(Guard.Requests).IsEquivalentTo([Operation.CheckForModUpdates]);
    }

    [Test]
    public async Task AcceptanceTestSixteen_TheMenuCheckShowsTheDialogAgain_AndUpdateSelectedUpdates()
    {
        var outdated = WorkshopMod(1000001, Baseline);
        CheckResult = Found(Outdated(outdated));
        Prompt.ChooseAsync(Arg.Any<IReadOnlyList<ModUpdateCandidate>>()).Returns(call => call.Arg<IReadOnlyList<ModUpdateCandidate>>());

        await Workflow.CheckAsync();

        await Updater.Received(1).UpdateAsync(
            Arg.Is<IReadOnlyList<InstalledMod>>(mods => mods.Single() == outdated),
            Arg.Any<IProgress<string>?>(),
            Arg.Any<IProgress<ModUpdateItemProgress>?>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AnUpdate_ReportsItsItemsToTheStrip_AndClearsItAfterwards()
    {
        var outdated = WorkshopMod(1000001, Baseline);
        var tilesDuringRun = -1;
        Updater.UpdateAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<IProgress<string>?>(), Arg.Any<IProgress<ModUpdateItemProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var items = call.Arg<IProgress<ModUpdateItemProgress>?>()!;
                items.Report(new ModUpdateItemProgress("workshop:1000001", "Mod", ModUpdateItemKind.Workshop, ModUpdateItemStage.Failed, "Broken"));
                tilesDuringRun = Strip.Tiles.Count;
                return new ModUpdateResult([], [new InstallFailure("Mod", "Broken")], [], []);
            });

        await Workflow.UpdateAsync([outdated]);

        await Assert.That(tilesDuringRun).IsEqualTo(1);
        await Assert.That(Strip.HasTiles).IsFalse();
    }

    [Test]
    public async Task ARefusedGuard_ChecksNothing()
    {
        Guard.Decision = GuardDecision.Refused;

        await Workflow.CheckAsync();

        await Checker.DidNotReceiveWithAnyArgs().CheckAsync(default!, default);
    }

    [Test]
    public async Task UpdateAll_UpdatesEveryOutdatedMod_WithoutTheDialog()
    {
        var first = WorkshopMod(1000001, Baseline);
        var second = WorkshopMod(1000002, Baseline);
        CheckResult = Found(Outdated(first), Outdated(second));

        await Workflow.UpdateAllAsync();

        await Prompt.DidNotReceiveWithAnyArgs().ChooseAsync(default!);
        await Assert.That(Guard.Requests).IsEquivalentTo([Operation.Update]);
        await Updater.Received(1).UpdateAsync(
            Arg.Is<IReadOnlyList<InstalledMod>>(mods => mods.Count == 2),
            Arg.Any<IProgress<string>?>(),
            Arg.Any<IProgress<ModUpdateItemProgress>?>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AFailedUpdate_IsShownInAnErrorDialog()
    {
        Updater.UpdateAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<IProgress<string>?>(), Arg.Any<IProgress<ModUpdateItemProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(new ModUpdateResult([], [new InstallFailure("Mod", "It was removed from the Workshop.")], [], []));

        await Workflow.UpdateAsync([WorkshopMod(1000001, Baseline)]);

        await Assert.That(Dialogs.Shown.Single().Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(Dialogs.Shown.Single().Message).Contains("It was removed from the Workshop.");
        await Assert.That(RefreshCount).IsEqualTo(0);
    }

    [Test]
    public async Task ACancelledUpdate_StillRefreshesTheLibrary_AndStaysCancelled()
    {
        Updater.UpdateAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<IProgress<string>?>(), Arg.Any<IProgress<ModUpdateItemProgress>?>(), Arg.Any<CancellationToken>())
            .Returns<Task<ModUpdateResult>>(_ => throw new OperationCanceledException());

        Task UpdateBothAsync() => Workflow.UpdateAsync([WorkshopMod(1000001, Baseline), WorkshopMod(1000002, Baseline)]);

        await Assert.That(UpdateBothAsync).Throws<OperationCanceledException>();
        await Assert.That(RefreshCount).IsEqualTo(1);
        await Assert.That(Dialogs.Shown).IsEmpty();
        await Assert.That(Strip.HasTiles).IsFalse();
    }

    [Test]
    public async Task AcceptanceTestSeventeen_SyncAllUnknown_ReinstallsOnlyTheUnknownBaselines_AfterConfirming()
    {
        var unknown = WorkshopMod(1000001, null);
        Loader.Snapshot = new LibrarySnapshot([unknown, WorkshopMod(1000002, Baseline), Fixture.Mod("MCM", "MCM")], null, []);
        Dialogs.Answer(true);

        await Workflow.SyncAllUnknownAsync();

        await Assert.That(Guard.Requests).IsEquivalentTo([Operation.SyncUnknown]);
        await Updater.Received(1).UpdateAsync(
            Arg.Is<IReadOnlyList<InstalledMod>>(mods => mods.Single() == unknown),
            Arg.Any<IProgress<string>?>(),
            Arg.Any<IProgress<ModUpdateItemProgress>?>(),
            Arg.Any<CancellationToken>());
        await Assert.That(RefreshCount).IsEqualTo(1);
    }

    [Test]
    public async Task SyncAllUnknown_LeavesAPinnedModWithAnUnknownBaseline_Alone()
    {
        Loader.Snapshot = new LibrarySnapshot([WorkshopMod(1000001, null, pinned: true)], null, []);

        await Workflow.SyncAllUnknownAsync();

        await Assert.That(Dialogs.Shown.Single().Kind).IsEqualTo(DialogKind.Information);
        await Updater.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default, default);
    }

    [Test]
    public async Task SyncAllUnknown_CancelledAtTheQuestion_ChangesNothing()
    {
        Loader.Snapshot = new LibrarySnapshot([WorkshopMod(1000001, null)], null, []);
        Dialogs.Answer(false);

        await Workflow.SyncAllUnknownAsync();

        await Updater.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default, default);
    }

    [Test]
    public async Task SyncAllUnknown_WithNoUnknownBaseline_SaysSo()
    {
        Loader.Snapshot = new LibrarySnapshot([WorkshopMod(1000001, Baseline)], null, []);

        await Workflow.SyncAllUnknownAsync();

        await Assert.That(Dialogs.Shown.Single().Kind).IsEqualTo(DialogKind.Information);
        await Updater.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default, default);
    }

    [Test]
    public async Task SyncAllUnknown_WithAFailedScan_ShowsTheErrorInADialog_AndSyncsNothing()
    {
        Loader.Failure = new IOException("The mods folder can't be read");

        await Workflow.SyncAllUnknownAsync();

        var dialog = Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Title).IsEqualTo(ModUpdateWorkflow.SyncTitle);
        await Assert.That(dialog.Message).IsEqualTo("The mods folder can't be read");
        await Updater.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default, default);
    }

    [Test]
    public async Task ARowsSync_UsesTheSyncUnknownGuard()
    {
        await Workflow.SyncAsync([WorkshopMod(1000001, null)]);

        await Assert.That(Guard.Requests).IsEquivalentTo([Operation.SyncUnknown]);
        await Updater.ReceivedWithAnyArgs(1).UpdateAsync(default!, default, default, default);
    }
}