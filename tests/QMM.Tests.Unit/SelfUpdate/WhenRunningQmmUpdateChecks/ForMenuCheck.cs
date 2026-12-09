using NSubstitute;

using QMM.App.Dialogs.Models;
using QMM.App.SelfUpdate.Services;
using QMM.App.SelfUpdate.ViewModels;
using QMM.Core.SelfUpdate.Models;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.SelfUpdate.WhenRunningQmmUpdateChecks;

public class ForMenuCheck : WorkflowTestBase
{
    [Test]
    public async Task UpToDate_SaysSo()
    {
        await Workflow.CheckAsync();

        var shown = Dialogs.Shown.Single();
        await Assert.That(shown.Kind).IsEqualTo(DialogKind.Information);
        await Assert.That(shown.Title).IsEqualTo(SelfUpdateWorkflow.Title);
        await Assert.That(shown.Message).IsEqualTo("You're on the latest version (0.1.0).");
    }

    [Test]
    [Arguments(QmmUpdateChannel.Stable, "Stable releases")]
    [Arguments(QmmUpdateChannel.ReleaseCandidate, "Release candidates")]
    [Arguments(QmmUpdateChannel.Developer, "Developer builds")]
    public async Task AChannelWithoutReleases_SaysSo_NamingTheChannel(QmmUpdateChannel channel, string label)
    {
        Settings.CurrentValue.QmmUpdateChannel = channel;
        CheckResult = SelfUpdateCheckResult.NoReleaseOnChannel("0.1.0");

        await Workflow.CheckAsync();

        var shown = Dialogs.Shown.Single();
        await Assert.That(shown.Kind).IsEqualTo(DialogKind.Information);
        await Assert.That(shown.Message)
            .IsEqualTo($"No QMM release has been published on the update channel \"{label}\" yet. You're running 0.1.0.");
    }

    [Test]
    public async Task AChannelWithoutReleases_NamesTheChannelTheCheckUsed()
    {
        // A release candidate checks at least the release-candidate channel, whatever the setting says.
        RunningVersion = "0.1.0-rc.1";
        CheckResult = SelfUpdateCheckResult.NoReleaseOnChannel("0.1.0-rc.1");

        await Workflow.CheckAsync();

        await Assert.That(Dialogs.Shown.Single().Message).Contains("\"Release candidates\"");
    }

    [Test]
    public async Task AFailure_ShowsAnErrorDialog_AndNoNote()
    {
        CheckResult = SelfUpdateCheckResult.Failed("0.1.0", "GitHub rate limit reached, try again after 14:05.");

        await Workflow.CheckAsync();

        var shown = Dialogs.Shown.Single();
        await Assert.That(shown.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(shown.Title).IsEqualTo(SelfUpdateWorkflow.CheckFailedTitle);
        await Assert.That(shown.Message).IsEqualTo("GitHub rate limit reached, try again after 14:05.");
        await Assert.That(Notes.Notes).IsEmpty();
    }

    [Test]
    public async Task AcceptanceTestTwenty_AfterLaterAtStartup_TheMenuOffersItAgain()
    {
        CheckResult = SelfUpdateCheckResult.Available(Offer);
        await Workflow.RunAsync();

        await Workflow.CheckAsync();

        await Assert.That(Dialogs.Shown.Count(dialog => dialog.ViewModel is SelfUpdateDialogViewModel)).IsEqualTo(2);
    }

    [Test]
    public async Task UpdateNow_RunsAsAnOperation()
    {
        CheckResult = SelfUpdateCheckResult.Available(Offer);
        IReadOnlyList<string> runningDuringUpdate = [];
        Service.UpdateAsync(Arg.Any<SelfUpdateOffer>(), Arg.Any<QmmUpdateChannel>(), Arg.Any<IProgress<int>?>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                runningDuringUpdate = [.. Tracker.Running];
                return SelfUpdateOutcome.Restarting;
            });
        ClickUpdateNow();

        await Workflow.CheckAsync();

        await Assert.That(runningDuringUpdate).IsEquivalentTo([SelfUpdateWorkflow.OperationName]);
        await Assert.That(Tracker.IsBusy).IsFalse();
    }

    [Test]
    public async Task AnOperationThatStartedMeanwhile_BlocksTheUpdate()
    {
        CheckResult = SelfUpdateCheckResult.Available(Offer);
        string? error = null;
        Dialogs.AnswerDialog<SelfUpdateDialogViewModel>(prompt =>
        {
            // The button was enabled when the prompt opened; an install starts before the click is handled.
            using (Tracker.Begin("Installing 3 mods"))
            {
                prompt.UpdateNowCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            }

            error = prompt.Error;
            return prompt.Result;
        });

        await Workflow.CheckAsync();

        await Service.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default, default);
        await Assert.That(error).Contains("\"Installing 3 mods\" is still running");
        await Assert.That(Lifetime.ShutdownCalls).IsEmpty();
    }
}