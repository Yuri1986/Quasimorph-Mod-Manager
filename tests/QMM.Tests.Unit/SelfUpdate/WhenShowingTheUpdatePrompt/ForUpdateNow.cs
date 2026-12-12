using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.SelfUpdate.ViewModels;
using QMM.Core.Operations.Services;
using QMM.Core.SelfUpdate.Models;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.SelfUpdate.WhenShowingTheUpdatePrompt;

public class ForUpdateNow
{
    private static readonly SelfUpdateOffer Offer = new(
        "0.1.0",
        "0.1.1",
        "  Fixed the queue.\n",
        new Uri("https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases/tag/v0.1.1"),
        UpdatesInPlace: true);

    private static SelfUpdateDialogViewModel Prompt(
        Func<IProgress<int>, CancellationToken, Task<SelfUpdateOutcome>> update,
        SelfUpdateOffer? offer = null) =>
        new(offer ?? Offer, update, new OperationTracker(), new ImmediateUiDispatcher(), NullLogger<SelfUpdateDialogViewModel>.Instance);

    [Test]
    public async Task ItShowsBothVersions_AndTheNotes()
    {
        using var prompt = Prompt((_, _) => Task.FromResult(SelfUpdateOutcome.Restarting));

        await Assert.That(prompt.Title).IsEqualTo("QMM update");
        await Assert.That(prompt.Heading).IsEqualTo("QMM 0.1.1 is available (you have 0.1.0).");
        await Assert.That(prompt.ReleaseNotes).IsEqualTo("Fixed the queue.");
        await Assert.That(prompt.IsManualCopy).IsFalse();
    }

    [Test]
    public async Task AManualCopy_IsToldThatUpdateNowOpensTheReleasePage()
    {
        using var prompt = Prompt((_, _) => Task.FromResult(SelfUpdateOutcome.ReleasePageOpened), Offer with { UpdatesInPlace = false, ReleaseNotes = null });

        await Assert.That(prompt.IsManualCopy).IsTrue();
        await Assert.That(prompt.ReleaseNotes).IsEqualTo(SelfUpdateDialogViewModel.NoNotesText);
        await Assert.That(prompt.UpdateNowTip).IsEqualTo("Open the release page in your browser");
    }

    [Test]
    public async Task Later_ClosesWithoutAnOutcome()
    {
        using var prompt = Prompt((_, _) => Task.FromResult(SelfUpdateOutcome.Restarting));
        var closed = false;
        prompt.CloseRequested += (_, _) => closed = true;

        prompt.LaterCommand.Execute(null);

        await Assert.That(closed).IsTrue();
        await Assert.That(prompt.Result).IsNull();
    }

    [Test]
    public async Task UpdateNow_ShowsProgress_ThenClosesWithTheOutcome()
    {
        var gate = new TaskCompletionSource<SelfUpdateOutcome>();
        IProgress<int>? sink = null;
        using var prompt = Prompt((progress, _) =>
        {
            sink = progress;
            return gate.Task;
        });

        var running = prompt.UpdateNowCommand.ExecuteAsync(null);
        sink!.Report(42);
        var updating = prompt.IsUpdating;
        var progressText = prompt.ProgressText;
        var laterEnabled = prompt.LaterCommand.CanExecute(null);
        var cancelEnabled = prompt.CancelCommand.CanExecute(null);
        gate.SetResult(SelfUpdateOutcome.Restarting);
        await running;

        await Assert.That(updating).IsTrue();
        await Assert.That(progressText).IsEqualTo("Downloading QMM 0.1.1: 42 %");
        await Assert.That(laterEnabled).IsFalse();
        await Assert.That(cancelEnabled).IsTrue();
        await Assert.That(prompt.Result).IsEqualTo(SelfUpdateOutcome.Restarting);
    }

    [Test]
    public async Task Cancel_StopsTheDownload_AndKeepsThePromptOpen()
    {
        using var prompt = Prompt(async (_, token) =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return SelfUpdateOutcome.Restarting;
        });
        var closed = false;
        prompt.CloseRequested += (_, _) => closed = true;

        var running = prompt.UpdateNowCommand.ExecuteAsync(null);
        prompt.CancelCommand.Execute(null);
        await running;

        await Assert.That(closed).IsFalse();
        await Assert.That(prompt.IsUpdating).IsFalse();
        await Assert.That(prompt.Error).IsEqualTo("The download was cancelled. Nothing was changed.");
        await Assert.That(prompt.UpdateNowCommand.CanExecute(null)).IsTrue();
    }

    [Test]
    public async Task AFailure_StaysInThePrompt_SoItCanBeTriedAgain()
    {
        using var prompt = Prompt((_, _) => Task.FromException<SelfUpdateOutcome>(new HttpRequestException("Connection reset.")));

        await prompt.UpdateNowCommand.ExecuteAsync(null);

        await Assert.That(prompt.Error).IsEqualTo("The update failed: Connection reset.");
        await Assert.That(prompt.HasError).IsTrue();
        await Assert.That(prompt.UpdateNowCommand.CanExecute(null)).IsTrue();
        await Assert.That(prompt.Result).IsNull();
    }

    [Test]
    public async Task ClosingThePrompt_CancelsTheDownload()
    {
        var cancelled = false;
        var prompt = Prompt(async (_, token) =>
        {
            try
            {
                await Task.Delay(Timeout.Infinite, token);
            }
            catch (OperationCanceledException)
            {
                cancelled = true;
                throw;
            }

            return SelfUpdateOutcome.Restarting;
        });

        var running = prompt.UpdateNowCommand.ExecuteAsync(null);
        prompt.Dispose();
        await running;

        await Assert.That(cancelled).IsTrue();
    }
}