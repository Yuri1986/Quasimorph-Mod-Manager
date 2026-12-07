using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.Services;
using QMM.App.Library.Services;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Removal.Services;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.Operations.Models;
using QMM.Core.Operations.Services;
using QMM.Core.Removal.Abstractions;
using QMM.Core.Removal.Models;
using QMM.Core.Trash.Exceptions;
using QMM.Core.Trash.Models;
using QMM.Tests.Common.Dialogs.Services;

namespace QMM.Tests.Unit.Removal.WhenRemovingSeveralModsFromUi;

/// <summary>
/// Spec "Remove", several mods: one guard check, one confirmation that lists them, every folder tried, and the
/// failures shown together at the end.
/// </summary>
public class ForGuardAndConfirmation
{
    private readonly IOperationGuard _guard = Substitute.For<IOperationGuard>();
    private readonly IModRemover _remover = Substitute.For<IModRemover>();
    private readonly RecordingDialogService _dialogs = new();
    private readonly OperationTracker _tracker = new();

    public ForGuardAndConfirmation()
    {
        _guard.EnsureAsync(Operation.Remove, Arg.Any<CancellationToken>()).Returns(GuardDecision.Proceed);
        _remover.RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => Removed(call.Arg<string>(), TrashDestination.SystemTrash));
    }

    [Test]
    public async Task RefusedGuard_AsksNothing_AndRemovesNothing()
    {
        _guard.EnsureAsync(Operation.Remove, Arg.Any<CancellationToken>()).Returns(GuardDecision.Refused);

        var removed = await Workflow().RemoveAsync(Mods("A", "B"));

        await Assert.That(removed).IsEqualTo(0);
        await Assert.That(_dialogs.Shown).IsEmpty();
        await _remover.DidNotReceiveWithAnyArgs().RemoveAsync(default!, default);
    }

    [Test]
    public async Task OneConfirmation_ListsEveryMod_AndCountsTheManualOnes()
    {
        _dialogs.Answer(false);

        var removed = await Workflow().RemoveAsync(Mods("A", "B", "C"));

        await Assert.That(removed).IsEqualTo(0);
        var question = _dialogs.Shown.Single();
        await Assert.That(question.Kind).IsEqualTo(DialogKind.Question);
        await Assert.That(question.Message!).Contains("Remove these 3 mods?");
        await Assert.That(question.Message!).Contains("• A");
        await Assert.That(question.Message!).Contains("• C");
        await Assert.That(question.Message!).Contains("didn't install 3 of them");
        await _remover.DidNotReceiveWithAnyArgs().RemoveAsync(default!, default);
    }

    [Test]
    public async Task ALongList_NamesTheFirstTen()
    {
        _dialogs.Answer(false);

        await Workflow().RemoveAsync(Mods([.. Enumerable.Range(1, 12).Select(index => $"Mod{index:00}")]));

        var message = _dialogs.Shown.Single().Message!;
        await Assert.That(message).Contains("• Mod10");
        await Assert.That(message).DoesNotContain("• Mod11");
        await Assert.That(message).Contains("• and 2 more");
    }

    [Test]
    public async Task Confirmed_RemovesEveryFolder_WithoutFurtherDialogs()
    {
        _dialogs.Answer(true);

        var removed = await Workflow().RemoveAsync(Mods("A", "B"));

        await Assert.That(removed).IsEqualTo(2);
        await Assert.That(_dialogs.Shown.Count).IsEqualTo(1);
        await _remover.Received(1).RemoveAsync("A", Arg.Any<CancellationToken>());
        await _remover.Received(1).RemoveAsync("B", Arg.Any<CancellationToken>());
        await Assert.That(_tracker.IsBusy).IsFalse();
    }

    [Test]
    public async Task AFailedFolder_DoesntStopTheOthers_AndIsReportedOnceAtTheEnd()
    {
        _dialogs.Answer(true);
        _remover.RemoveAsync("A", Arg.Any<CancellationToken>())
            .Returns<Task<ModRemovalResult>>(_ => throw new TrashFailedException("Couldn't move A to the trash."));
        _remover.RemoveAsync("B", Arg.Any<CancellationToken>()).Returns(Removed("B", TrashDestination.FallbackFolder));

        var removed = await Workflow().RemoveAsync(Mods("A", "B"));

        await Assert.That(removed).IsEqualTo(1);
        await Assert.That(_dialogs.Shown.Count).IsEqualTo(2);
        await Assert.That(_dialogs.Shown[1].Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(_dialogs.Shown[1].Message!).Contains("Removed 1 of 2 mods");
        await Assert.That(_dialogs.Shown[1].Message!).Contains("A: Couldn't move A");
        await Assert.That(_dialogs.Shown[1].Message!).Contains("fallback/B");
    }

    [Test]
    public async Task OneMod_AsksTheSingleModQuestion()
    {
        _dialogs.Answer(true);

        var removed = await Workflow().RemoveAsync(Mods("A"));

        await Assert.That(removed).IsEqualTo(1);
        await Assert.That(_dialogs.Shown.Single().Message!).StartsWith("Remove A?");
    }

    private static List<InstalledMod> Mods(params string[] folders) =>
    [
        .. folders.Select(folder => new InstalledMod(
            folder,
            "mods/" + folder,
            new ManifestReadResult(ManifestStatus.Valid, new ModManifest(folder, [], []), null),
            new ManualModSource(),
            null,
            null)),
    ];

    private ModRemovalWorkflow Workflow() =>
        new(_guard, _dialogs, _tracker, _remover, new ModDisplayFormatter(new ModSourceDetector(), TimeProvider.System), new ShortListFormatter(), NullLogger<ModRemovalWorkflow>.Instance);

    private static ModRemovalResult Removed(string folder, TrashDestination destination) => new(
        folder,
        folder,
        new TrashResult(destination, destination == TrashDestination.FallbackFolder ? "fallback/" + folder : null, []),
        true,
        []);
}