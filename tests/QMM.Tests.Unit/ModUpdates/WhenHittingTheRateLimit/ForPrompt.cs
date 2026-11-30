using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using QMM.App.ModUpdates.Services;
using QMM.App.ModUpdates.ViewModels;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenHittingTheRateLimit;

public class ForPrompt
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 13, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(Now);
    private readonly RecordingDialogService _dialogs = new();

    public ForPrompt() => _time.SetLocalTimeZone(TimeZoneInfo.Utc);

    [Test]
    public async Task TheDialog_ShowsTheResetTime_AndTheTimeLeftOnTheWaitButton()
    {
        using var dialog = CreateDialog(Now.AddMinutes(65).AddSeconds(4));

        await Assert.That(dialog.Message).Contains("resets at 14:05");
        await Assert.That(dialog.WaitText).IsEqualTo("Wait (65:04)");
    }

    [Test]
    public async Task TheWaitButton_CountsDown()
    {
        using var dialog = CreateDialog(Now.AddMinutes(2));

        _time.Advance(TimeSpan.FromSeconds(3));

        await Assert.That(dialog.WaitText).IsEqualTo("Wait (01:57)");
    }

    [Test]
    public async Task WhenTheCountdownRunsOut_TheDialogClosesAsWait()
    {
        using var dialog = CreateDialog(Now.AddSeconds(5));
        var closed = 0;
        dialog.CloseRequested += (_, _) => closed++;

        _time.Advance(TimeSpan.FromSeconds(10));

        await Assert.That(closed).IsEqualTo(1);
        await Assert.That(dialog.Result).IsTrue();
    }

    [Test]
    public async Task StopNow_ClosesAsStop()
    {
        using var dialog = CreateDialog(Now.AddMinutes(2));

        dialog.StopCommand.Execute(null);

        await Assert.That(dialog.Result).IsFalse();
    }

    [Test]
    public async Task Wait_ClosesAsWait()
    {
        using var dialog = CreateDialog(Now.AddMinutes(2));

        dialog.WaitCommand.Execute(null);

        await Assert.That(dialog.Result).IsTrue();
    }

    [Test]
    public async Task StopNow_ReturnsFalse_WithoutWaiting()
    {
        _dialogs.AnswerDialog<GitHubRateLimitDialogViewModel>(dialog =>
        {
            dialog.StopCommand.Execute(null);
            return dialog.Result;
        });

        var wait = await CreatePrompt().WaitForResetAsync(Now.AddMinutes(2));

        await Assert.That(wait).IsFalse();
        await Assert.That(_dialogs.Shown.Single().ViewModel).IsTypeOf<GitHubRateLimitDialogViewModel>();
    }

    [Test]
    public async Task Wait_ReturnsTrue_OnlyAfterTheResetTime()
    {
        _dialogs.AnswerDialog<GitHubRateLimitDialogViewModel>(dialog =>
        {
            dialog.WaitCommand.Execute(null);
            return dialog.Result;
        });

        var waiting = CreatePrompt().WaitForResetAsync(Now.AddMinutes(2));
        _time.Advance(TimeSpan.FromMinutes(2));
        var finishedAtReset = waiting.IsCompleted;
        _time.Advance(DialogGitHubRateLimitPrompt.ResetMargin);

        await Assert.That(finishedAtReset).IsFalse();
        await Assert.That(await waiting).IsTrue();
    }

    [Test]
    public async Task AResetTimeInThePast_ShowsNoDialog()
    {
        var waiting = CreatePrompt().WaitForResetAsync(Now.AddSeconds(-1));
        _time.Advance(DialogGitHubRateLimitPrompt.ResetMargin);

        await Assert.That(await waiting).IsTrue();
        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    private GitHubRateLimitDialogViewModel CreateDialog(DateTimeOffset resetAt) =>
        new(resetAt, _time, new ImmediateUiDispatcher());

    private DialogGitHubRateLimitPrompt CreatePrompt() =>
        new(_dialogs, _time, new ImmediateUiDispatcher(), NullLogger<DialogGitHubRateLimitPrompt>.Instance);
}