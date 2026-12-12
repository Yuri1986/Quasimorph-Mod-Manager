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
public class ForGuardAndConfirmation : RemovalWorkflowTestBase
{
    private static readonly InstalledMod Mcm = new(
        "MCM", "mods/MCM", new ManifestReadResult(ManifestStatus.Valid, new ModManifest("Crynano_ModConfigMenu", [], []), null),
        new ManualModSource(), null, null);

    public ForGuardAndConfirmation()
    {
        Remover.RemoveAsync("MCM", Arg.Any<CancellationToken>()).Returns(Removed("MCM", "Crynano_ModConfigMenu", TrashDestination.SystemTrash));
    }

    [Test]
    public async Task RefusedGuard_AsksNothing_AndRemovesNothing()
    {
        Guard.EnsureAsync(Operation.Remove, Arg.Any<CancellationToken>()).Returns(GuardDecision.Refused);

        var removed = await Workflow().RemoveAsync(Mcm);

        await Assert.That(removed).IsFalse();
        await Assert.That(Dialogs.Shown).IsEmpty();
        await Remover.DidNotReceiveWithAnyArgs().RemoveAsync(default!, default);
    }

    [Test]
    public async Task TheConfirmation_NamesTheModAsTheLibraryDoes()
    {
        // No title recorded: the library shows the folder name without its Workshop ID, and so does the question.
        var mod = Mcm with { Folder = "3469678797 Mod Configuration Menu", FolderPath = "mods/3469678797 Mod Configuration Menu" };
        Dialogs.Answer(false);

        await Workflow().RemoveAsync(mod);

        await Assert.That(Dialogs.Shown.Single().Message!).StartsWith("Remove Mod Configuration Menu?");
    }

    [Test]
    public async Task DeclinedConfirmation_RemovesNothing()
    {
        Dialogs.Answer(false);

        var removed = await Workflow().RemoveAsync(Mcm);

        await Assert.That(removed).IsFalse();
        await Assert.That(Dialogs.Shown.Single().Kind).IsEqualTo(DialogKind.Question);
        await Assert.That(Dialogs.Shown.Single().Message!).Contains("didn't install");
        await Remover.DidNotReceiveWithAnyArgs().RemoveAsync(default!, default);
    }

    [Test]
    public async Task ConfirmedRemoval_RemovesTheFolder_WithoutFurtherDialogs()
    {
        Dialogs.Answer(true);

        var removed = await Workflow().RemoveAsync(Mcm);

        await Assert.That(removed).IsTrue();
        await Assert.That(Dialogs.Shown.Count).IsEqualTo(1);
        await Remover.Received(1).RemoveAsync("MCM", Arg.Any<CancellationToken>());
        await Assert.That(Tracker.IsBusy).IsFalse();
    }

    [Test]
    public async Task FallbackTrash_IsReported()
    {
        Dialogs.Answer(true);
        Remover.RemoveAsync("MCM", Arg.Any<CancellationToken>()).Returns(Removed("MCM", "Crynano_ModConfigMenu", TrashDestination.FallbackFolder));

        await Workflow().RemoveAsync(Mcm);

        await Assert.That(Dialogs.Shown[1].Kind).IsEqualTo(DialogKind.Information);
        await Assert.That(Dialogs.Shown[1].Message!).Contains("fallback/MCM");
    }

    [Test]
    public async Task FailedTrash_ShowsAnError()
    {
        Dialogs.Answer(true);
        Remover.RemoveAsync("MCM", Arg.Any<CancellationToken>())
            .Returns<Task<ModRemovalResult>>(_ => throw new TrashFailedException("Couldn't move MCM to the trash."));

        var removed = await Workflow().RemoveAsync(Mcm);

        await Assert.That(removed).IsFalse();
        await Assert.That(Dialogs.Shown[1].Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(Dialogs.Shown[1].Message!).Contains("Couldn't move MCM");
    }
}