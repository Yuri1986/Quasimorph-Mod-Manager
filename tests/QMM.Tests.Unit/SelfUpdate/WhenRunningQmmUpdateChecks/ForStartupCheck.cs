using NSubstitute;

using QMM.App.SelfUpdate.Services;
using QMM.App.SelfUpdate.ViewModels;
using QMM.Core.SelfUpdate.Models;

namespace QMM.Tests.Unit.SelfUpdate.WhenRunningQmmUpdateChecks;

public class ForStartupCheck : WorkflowTestBase
{
    [Test]
    public async Task UpToDate_ShowsNothing_AndGoesOn()
    {
        var restarting = await Workflow.RunAsync();

        await Assert.That(restarting).IsFalse();
        await Assert.That(Dialogs.Shown).IsEmpty();
        await Assert.That(Notes.Notes).IsEmpty();
    }

    [Test]
    public async Task ANewerVersion_ShowsThePrompt()
    {
        CheckResult = SelfUpdateCheckResult.Available(Offer);

        await Workflow.RunAsync();

        var prompt = await Assert.That(Dialogs.Shown.Single().ViewModel).IsTypeOf<SelfUpdateDialogViewModel>();
        await Assert.That(prompt!.Heading).IsEqualTo("QMM 0.1.1 is available (you have 0.1.0).");
    }

    [Test]
    public async Task AcceptanceTestTwenty_Later_GoesOnToTheModCheck()
    {
        CheckResult = SelfUpdateCheckResult.Available(Offer);

        var restarting = await Workflow.RunAsync();

        await Assert.That(restarting).IsFalse();
        await Service.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default, default);
        await Assert.That(Lifetime.ShutdownCalls).IsEmpty();
    }

    [Test]
    public async Task UpdateNow_OnAVelopackCopy_ShutsDownToRestart()
    {
        CheckResult = SelfUpdateCheckResult.Available(Offer);
        ClickUpdateNow();

        var restarting = await Workflow.RunAsync();

        await Assert.That(restarting).IsTrue();
        await Assert.That(Lifetime.ShutdownCalls).IsEquivalentTo([0]);
    }

    [Test]
    public async Task UpdateNow_OnAManualCopy_GoesOn()
    {
        CheckResult = SelfUpdateCheckResult.Available(Offer with { UpdatesInPlace = false });
        Outcome = SelfUpdateOutcome.ReleasePageOpened;
        ClickUpdateNow();

        var restarting = await Workflow.RunAsync();

        await Assert.That(restarting).IsFalse();
        await Assert.That(Lifetime.ShutdownCalls).IsEmpty();
    }

    [Test]
    public async Task ThePreReleaseSetting_IsUsed()
    {
        Settings.CurrentValue.IncludeQmmPreReleases = true;

        await Workflow.RunAsync();

        await Service.Received(1).CheckAsync(true, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AReleaseCandidate_CountsPreReleases_WithTheSettingOff()
    {
        RunningVersion = "0.1.0-rc.1";
        Settings.CurrentValue.IncludeQmmPreReleases = false;

        await Workflow.RunAsync();

        await Service.Received(1).CheckAsync(true, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AStableRelease_IgnoresPreReleases_WithTheSettingOff()
    {
        Settings.CurrentValue.IncludeQmmPreReleases = false;

        await Workflow.RunAsync();

        await Service.Received(1).CheckAsync(false, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AFailure_IsOnlyAStatusBarNote()
    {
        CheckResult = SelfUpdateCheckResult.Failed("0.1.0", "Couldn't reach GitHub: offline");

        var restarting = await Workflow.RunAsync();

        await Assert.That(restarting).IsFalse();
        await Assert.That(Dialogs.Shown).IsEmpty();
        await Assert.That(Notes.Notes).IsEquivalentTo([SelfUpdateWorkflow.StartupNotePrefix + "Couldn't reach GitHub: offline"]);
    }

    [Test]
    public async Task AnUnexpectedException_IsQuietToo()
    {
        Service.CheckAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<SelfUpdateCheckResult>(new InvalidOperationException("Broken feed.")));

        var restarting = await Workflow.RunAsync();

        await Assert.That(restarting).IsFalse();
        await Assert.That(Dialogs.Shown).IsEmpty();
        await Assert.That(Notes.Notes.Single()).Contains("Broken feed.");
    }

    [Test]
    public async Task ALaterSuccessfulCheck_RemovesTheNote()
    {
        CheckResult = SelfUpdateCheckResult.Failed("0.1.0", "offline");
        await Workflow.RunAsync();
        CheckResult = SelfUpdateCheckResult.UpToDate("0.1.0");

        await Workflow.CheckAsync();

        await Assert.That(Notes.Notes).IsEmpty();
    }
}