using NSubstitute;

using QMM.App.ModUpdates.Services;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Core.Operations.Models;
using QMM.Tests.Unit.ModUpdates.WhenRunningUpdateCommands;

namespace QMM.Tests.Unit.ModUpdates.WhenSetupFoundMods;

/// <summary>
/// Issue #136: after a finished first-run wizard, QMM offers to sync every Workshop mod with an unknown baseline at once
/// ("Yes, sync all") or to leave them to the user ("No, I'll choose").
/// </summary>
public class ShouldOfferToSyncThem : WorkflowTestBase
{
    [Test]
    public async Task YesSyncAll_ReinstallsOnlyTheUnknownBaselines_ThroughTheSyncUnknownGuard()
    {
        var unknown = WorkshopMod(1000001, null);
        var alsoUnknown = WorkshopMod(1000003, null);
        Loader.Snapshot = new LibrarySnapshot([unknown, WorkshopMod(1000002, Baseline), alsoUnknown, Fixture.Mod("MCM", "MCM")], null, []);
        Dialogs.Answer(true);

        await Workflow.OfferSyncAfterSetupAsync();

        var question = Dialogs.Shown.Single();
        await Assert.That(question.Title).IsEqualTo(ModUpdateWorkflow.FoundModsTitle);
        await Assert.That(question.Message).Contains("found 2 Workshop mods");
        await Assert.That(question.Message).Contains("may take some time");
        await Assert.That(Guard.Requests).IsEquivalentTo([Operation.SyncUnknown]);
        await Updater.Received(1).UpdateAsync(
            Arg.Is<IReadOnlyList<InstalledMod>>(mods => mods.Count == 2 && mods.Contains(unknown) && mods.Contains(alsoUnknown)),
            Arg.Any<IProgress<string>?>(),
            Arg.Any<IProgress<ModUpdateItemProgress>?>(),
            Arg.Any<CancellationToken>());
        await Assert.That(RefreshCount).IsEqualTo(1);
    }

    [Test]
    public async Task NoIllChoose_LeavesThemUnsynced()
    {
        Loader.Snapshot = new LibrarySnapshot([WorkshopMod(1000001, null)], null, []);
        Dialogs.Answer(false);

        await Workflow.OfferSyncAfterSetupAsync();

        await Assert.That(Dialogs.Shown).Count().IsEqualTo(1);
        await Assert.That(Guard.Requests).IsEmpty();
        await Updater.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default, default);
    }

    [Test]
    public async Task WithNoUnknownBaseline_AsksNothing()
    {
        Loader.Snapshot = new LibrarySnapshot([WorkshopMod(1000001, Baseline), Fixture.Mod("MCM", "MCM")], null, []);

        await Workflow.OfferSyncAfterSetupAsync();

        await Assert.That(Dialogs.Shown).IsEmpty();
        await Updater.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default, default);
    }

    [Test]
    public async Task WithInvalidSyncSettings_AsksNothing_AndDoesntScan()
    {
        Preflight.InvalidModsFolder = true;
        Loader.Snapshot = new LibrarySnapshot([WorkshopMod(1000001, null)], null, []);

        await Workflow.OfferSyncAfterSetupAsync();

        await Assert.That(Dialogs.Shown).IsEmpty();
        await Assert.That(Loader.LoadCount).IsEqualTo(0);
    }

    [Test]
    public async Task AFailedScan_IsQuiet()
    {
        Loader.Failure = new IOException("The mods folder can't be read");

        await Workflow.OfferSyncAfterSetupAsync();

        await Assert.That(Dialogs.Shown).IsEmpty();
        await Updater.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default, default);
    }
}