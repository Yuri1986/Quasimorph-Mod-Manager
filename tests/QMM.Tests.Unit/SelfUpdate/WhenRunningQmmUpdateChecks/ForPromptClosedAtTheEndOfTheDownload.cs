using NSubstitute;

using QMM.App.SelfUpdate.ViewModels;
using QMM.Core.SelfUpdate.Models;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.SelfUpdate.WhenRunningQmmUpdateChecks;

/// <summary>
/// Review PA-A5: the prompt closed through the window's title bar just as the download completed. The update was
/// already set to be applied at exit, but the closed prompt had no result, so QMM didn't shut down and the update was
/// applied at some later exit. The workflow now takes the outcome from the update itself.
/// </summary>
public class ForPromptClosedAtTheEndOfTheDownload : WorkflowTestBase
{
    private readonly TaskCompletionSource<SelfUpdateOutcome> _download = new();

    public ForPromptClosedAtTheEndOfTheDownload()
    {
        CheckResult = SelfUpdateCheckResult.Available(Offer);
        Service.UpdateAsync(Arg.Any<SelfUpdateOffer>(), Arg.Any<QmmUpdateChannel>(), Arg.Any<IProgress<int>?>(), Arg.Any<CancellationToken>())
            .Returns(_ => _download.Task);

        // "Update now" starts; the window is closed before the download's end reaches the prompt.
        Dialogs.AnswerDialog<SelfUpdateDialogViewModel>(prompt =>
        {
            _ = prompt.UpdateNowCommand.ExecuteAsync(null);
            return null;
        });
    }

    [Test]
    public async Task AnArmedUpdate_StillShutsQmmDown()
    {
        var checking = Workflow.RunAsync();
        _download.SetResult(SelfUpdateOutcome.Restarting);

        await Assert.That(await checking).IsTrue();
        await Assert.That(Lifetime.ShutdownCalls).IsEquivalentTo([0]);
    }

    [Test]
    public async Task ACancelledDownload_IsPutOff()
    {
        var checking = Workflow.RunAsync();
        _download.SetCanceled();

        await Assert.That(await checking).IsFalse();
        await Assert.That(Lifetime.ShutdownCalls).IsEmpty();
    }
}