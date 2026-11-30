using NSubstitute;

using QMM.App.ModUpdates.Services;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Core.Operations.Models;

namespace QMM.Tests.Unit.ModUpdates.WhenRunningUpdateCommands;

public class ForStartupCheck : WorkflowTestBase
{
    [Test]
    public async Task AcceptanceTestSixteen_TheDialogListsOnlyTheOutdatedMod_AndNotNowUpdatesNothing()
    {
        var outdated = WorkshopMod(1000001, Baseline);
        Loader.Snapshot = new LibrarySnapshot([outdated, WorkshopMod(1000002, Baseline)], null, []);
        CheckResult = Found(Outdated(outdated));

        await Workflow.CheckOnStartupAsync();

        await Prompt.Received(1).ChooseAsync(Arg.Is<IReadOnlyList<ModUpdateCandidate>>(updates =>
            updates.Count == 1 && updates[0].Mod == outdated));
        await Updater.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default);
        await Assert.That(Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task ARateLimit_IsNotAskedAbout()
    {
        await Workflow.CheckOnStartupAsync();

        await Checker.Received(1).CheckAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), false, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task NothingOutdated_ShowsNoDialog()
    {
        await Workflow.CheckOnStartupAsync();

        await Prompt.DidNotReceiveWithAnyArgs().ChooseAsync(default!);
        await Assert.That(Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task AcceptanceTestEighteen_ANetworkFailure_IsOnlyAStatusBarNote()
    {
        CheckResult = Failed("Couldn't reach Steam: offline");

        await Workflow.CheckOnStartupAsync();

        await Assert.That(Dialogs.Shown).IsEmpty();
        await Assert.That(Notes.Notes).IsEquivalentTo([ModUpdateWorkflow.StartupNotePrefix + "Couldn't reach Steam: offline"]);
    }

    [Test]
    public async Task ALaterSuccessfulCheck_RemovesTheNote()
    {
        CheckResult = Failed("Couldn't reach Steam: offline");
        await Workflow.CheckOnStartupAsync();
        CheckResult = ModUpdateCheckResult.Empty;

        await Workflow.CheckOnStartupAsync();

        await Assert.That(Notes.Notes).IsEmpty();
    }

    [Test]
    public async Task AFailedScan_IsQuietToo()
    {
        Loader.Failure = new IOException("The mods folder is gone.");

        await Workflow.CheckOnStartupAsync();

        await Assert.That(Dialogs.Shown).IsEmpty();
        await Assert.That(Notes.Notes.Single()).Contains("The mods folder is gone.");
    }

    [Test]
    public async Task InvalidSettings_SkipTheCheckSilently()
    {
        Preflight.InvalidModsFolder = true;

        await Workflow.CheckOnStartupAsync();

        await Checker.DidNotReceiveWithAnyArgs().CheckAsync(default!, default);
        await Assert.That(Dialogs.Shown).IsEmpty();
        await Assert.That(Notes.Notes).IsEmpty();
        await Assert.That(Guard.Requests).IsEmpty();
    }

    [Test]
    public async Task ChosenUpdates_RunThroughTheUpdateGuard_AndRefreshTheLibrary()
    {
        var outdated = WorkshopMod(1000001, Baseline);
        CheckResult = Found(Outdated(outdated));
        Prompt.ChooseAsync(Arg.Any<IReadOnlyList<ModUpdateCandidate>>()).Returns(call => call.Arg<IReadOnlyList<ModUpdateCandidate>>());

        await Workflow.CheckOnStartupAsync();

        await Assert.That(Guard.Requests).IsEquivalentTo([Operation.Update]);
        await Updater.Received(1).UpdateAsync(
            Arg.Is<IReadOnlyList<InstalledMod>>(mods => mods.Single() == outdated),
            Arg.Any<IProgress<string>?>(),
            Arg.Any<CancellationToken>());
        await Assert.That(RefreshCount).IsEqualTo(1);
    }

    [Test]
    public async Task TheCheckResult_IsRememberedForTheLibrary()
    {
        var outdated = WorkshopMod(1000001, Baseline);
        CheckResult = Found(Outdated(outdated));

        await Workflow.CheckOnStartupAsync();

        await Assert.That(Statuses.Get(outdated.Folder)?.UpdatedAt).IsEqualTo(Baseline.AddDays(2));
    }
}