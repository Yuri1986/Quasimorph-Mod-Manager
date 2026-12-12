using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.SelfUpdate.ViewModels;
using QMM.Core.Operations.Services;
using QMM.Core.SelfUpdate.Models;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.SelfUpdate.WhenShowingTheUpdatePrompt;

public class ForOperationInProgress
{
    private static readonly SelfUpdateOffer Offer = new(
        "0.1.0",
        "0.1.1",
        null,
        new Uri("https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases/tag/v0.1.1"),
        UpdatesInPlace: true);

    private readonly OperationTracker _tracker = new();

    private SelfUpdateDialogViewModel Prompt() => new(
        Offer,
        (_, _) => Task.FromResult(SelfUpdateOutcome.Restarting),
        _tracker,
        new ImmediateUiDispatcher(),
        NullLogger<SelfUpdateDialogViewModel>.Instance);

    [Test]
    public async Task UpdateNow_IsDisabled_WithATooltipNamingTheOperation()
    {
        using var install = _tracker.Begin("Installing 3 mods");
        using var prompt = Prompt();

        await Assert.That(prompt.UpdateNowCommand.CanExecute(null)).IsFalse();
        await Assert.That(prompt.UpdateNowTip).Contains("\"Installing 3 mods\"");
        await Assert.That(prompt.LaterCommand.CanExecute(null)).IsTrue();
    }

    [Test]
    public async Task UpdateNow_IsEnabled_OnceTheOperationEnds()
    {
        using var prompt = Prompt();
        var install = _tracker.Begin("Installing 3 mods");
        var blocked = prompt.UpdateNowCommand.CanExecute(null);

        install.Dispose();

        await Assert.That(blocked).IsFalse();
        await Assert.That(prompt.UpdateNowCommand.CanExecute(null)).IsTrue();
        await Assert.That(prompt.UpdateNowTip).IsEqualTo("Download the update, then restart QMM to apply it");
    }

    [Test]
    public async Task AClosedPrompt_StopsWatching()
    {
        var prompt = Prompt();
        prompt.Dispose();

        using var install = _tracker.Begin("Installing 3 mods");

        await Assert.That(prompt.IsBlocked).IsFalse();
    }
}