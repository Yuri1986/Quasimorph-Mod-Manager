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

namespace QMM.Tests.Unit.Removal.WhenRemovingModFromUi;

/// <summary>
/// Remove goes through the guard (Rules 5–6, acceptance tests 3 and 11), then a confirmation, then the remover.
/// </summary>
public class ForGuardAndConfirmation
{
    private static readonly InstalledMod Mcm = new(
        "MCM", "mods/MCM", new ManifestReadResult(ManifestStatus.Valid, new ModManifest("Crynano_ModConfigMenu", [], []), null),
        new ManualModSource(), null, null);

    private readonly IOperationGuard _guard = Substitute.For<IOperationGuard>();
    private readonly IModRemover _remover = Substitute.For<IModRemover>();
    private readonly RecordingDialogService _dialogs = new();
    private readonly OperationTracker _tracker = new();

    public ForGuardAndConfirmation()
    {
        _guard.EnsureAsync(Operation.Remove, Arg.Any<CancellationToken>()).Returns(GuardDecision.Proceed);
        _remover.RemoveAsync("MCM", Arg.Any<CancellationToken>()).Returns(Removed(TrashDestination.SystemTrash));
    }

    [Test]
    public async Task RefusedGuard_AsksNothing_AndRemovesNothing()
    {
        _guard.EnsureAsync(Operation.Remove, Arg.Any<CancellationToken>()).Returns(GuardDecision.Refused);

        var removed = await Workflow().RemoveAsync(Mcm);

        await Assert.That(removed).IsFalse();
        await Assert.That(_dialogs.Shown).IsEmpty();
        await _remover.DidNotReceiveWithAnyArgs().RemoveAsync(default!, default);
    }

    [Test]
    public async Task TheConfirmation_NamesTheModAsTheLibraryDoes()
    {
        // No title recorded: the library shows the folder name without its Workshop ID, and so does the question.
        var mod = Mcm with { Folder = "3469678797 Mod Configuration Menu", FolderPath = "mods/3469678797 Mod Configuration Menu" };
        _dialogs.Answer(false);

        await Workflow().RemoveAsync(mod);

        await Assert.That(_dialogs.Shown.Single().Message!).StartsWith("Remove Mod Configuration Menu?");
    }

    [Test]
    public async Task DeclinedConfirmation_RemovesNothing()
    {
        _dialogs.Answer(false);

        var removed = await Workflow().RemoveAsync(Mcm);

        await Assert.That(removed).IsFalse();
        await Assert.That(_dialogs.Shown.Single().Kind).IsEqualTo(DialogKind.Question);
        await Assert.That(_dialogs.Shown.Single().Message!).Contains("didn't install");
        await _remover.DidNotReceiveWithAnyArgs().RemoveAsync(default!, default);
    }

    [Test]
    public async Task ConfirmedRemoval_RemovesTheFolder_WithoutFurtherDialogs()
    {
        _dialogs.Answer(true);

        var removed = await Workflow().RemoveAsync(Mcm);

        await Assert.That(removed).IsTrue();
        await Assert.That(_dialogs.Shown.Count).IsEqualTo(1);
        await _remover.Received(1).RemoveAsync("MCM", Arg.Any<CancellationToken>());
        await Assert.That(_tracker.IsBusy).IsFalse();
    }

    [Test]
    public async Task FallbackTrash_IsReported()
    {
        _dialogs.Answer(true);
        _remover.RemoveAsync("MCM", Arg.Any<CancellationToken>()).Returns(Removed(TrashDestination.FallbackFolder));

        await Workflow().RemoveAsync(Mcm);

        await Assert.That(_dialogs.Shown[1].Kind).IsEqualTo(DialogKind.Information);
        await Assert.That(_dialogs.Shown[1].Message!).Contains("fallback/MCM");
    }

    [Test]
    public async Task FailedTrash_ShowsAnError()
    {
        _dialogs.Answer(true);
        _remover.RemoveAsync("MCM", Arg.Any<CancellationToken>())
            .Returns<Task<ModRemovalResult>>(_ => throw new TrashFailedException("Couldn't move MCM to the trash."));

        var removed = await Workflow().RemoveAsync(Mcm);

        await Assert.That(removed).IsFalse();
        await Assert.That(_dialogs.Shown[1].Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(_dialogs.Shown[1].Message!).Contains("Couldn't move MCM");
    }

    private ModRemovalWorkflow Workflow() =>
        new(_guard, _dialogs, _tracker, _remover, new ModDisplayFormatter(new ModSourceDetector(), TimeProvider.System), new ShortListFormatter(), NullLogger<ModRemovalWorkflow>.Instance);

    private static ModRemovalResult Removed(TrashDestination destination) => new(
        "MCM",
        "Crynano_ModConfigMenu",
        new TrashResult(destination, destination == TrashDestination.FallbackFolder ? "fallback/MCM" : null, []),
        true,
        []);
}