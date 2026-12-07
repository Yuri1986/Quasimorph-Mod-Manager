using QMM.App.Dialogs.Models;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.Library.WhenCoordinatingScans;

/// <summary>
/// A failed scan is logged once and shown; a cancelled one passes through. Neither leaves a requester waiting.
/// </summary>
public class ForFailures : LibraryScanCoordinatorTestBase
{
    [Test]
    public async Task AFailedFirstScan_IsShownAndLoggedOnce_AndThePendingFollowUpStillRuns()
    {
        var first = Coordinator.ScanAsync();
        var scan = await Loader.StartedAsync(0);
        var second = Coordinator.ScanAsync();

        scan.Fail(new IOException("The device is not ready."));
        (await Loader.StartedAsync(1)).Complete(Snapshot("B"));
        await Released(first);
        await Released(second);

        var dialog = Builder.Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Title).IsEqualTo("Can't scan the mods folder");
        await Assert.That(dialog.Message).IsEqualTo("The device is not ready.");
        await Assert.That(ErrorLogCount).IsEqualTo(1);
        await Assert.That(ShownFolders()).IsEqualTo("B");
        await Assert.That(Coordinator.IsScanning).IsFalse();
    }

    [Test]
    public async Task AFailedFollowUp_IsShown_AndResetsIsScanning()
    {
        var first = Coordinator.ScanAsync();
        var scan = await Loader.StartedAsync(0);
        var second = Coordinator.ScanAsync();
        scan.Complete(Snapshot("A"));

        (await Loader.StartedAsync(1)).Fail(new IOException("The device is not ready."));
        await Released(first);
        await Released(second);

        await Assert.That(Builder.Dialogs.Shown.Count).IsEqualTo(1);
        await Assert.That(ErrorLogCount).IsEqualTo(1);
        await Assert.That(Coordinator.IsScanning).IsFalse();
    }

    // Pins the current behaviour: a follow-up can only throw when cancelled (other errors are shown). Its own
    // requesters and the ones that asked during it then return as if their scan had run, without a third scan, and the
    // cancellation reaches the caller that started the run.
    [Test]
    public async Task ACancelledFollowUp_ReleasesLaterRequesters_AndResetsIsScanning()
    {
        var first = Coordinator.ScanAsync();
        var scan = await Loader.StartedAsync(0);
        var second = Coordinator.ScanAsync();
        scan.Complete(Snapshot("A"));
        var followUp = await Loader.StartedAsync(1);
        var third = Coordinator.ScanAsync();

        followUp.Fail(new OperationCanceledException());
        await Released(second);
        await Released(third);

        await Assert.That(async () => await Released(first)).Throws<OperationCanceledException>();
        await Assert.That(Loader.Loads.Count).IsEqualTo(2);
        await Assert.That(Coordinator.IsScanning).IsFalse();
        await Assert.That(ScanningChanges).IsEquivalentTo([true, false], CollectionOrdering.Matching);
        await Assert.That(Builder.Dialogs.Shown).IsEmpty();
        await Assert.That(ErrorLogCount).IsEqualTo(0);
    }

    [Test]
    public async Task CancellingTheFirstCallersToken_DoesNotCancelTheFollowUpOfOthers()
    {
        using var cancellation = new CancellationTokenSource();
        var first = Coordinator.ScanAsync(cancellation.Token);
        var scan = await Loader.StartedAsync(0);
        var second = Coordinator.ScanAsync();

        cancellation.Cancel();
        var followUp = await Loader.StartedAsync(1);
        await Assert.That(scan.Task.IsCanceled).IsTrue();
        await Assert.That(followUp.Token.CanBeCanceled).IsFalse();
        await Assert.That(second.IsCompleted).IsFalse();
        followUp.Complete(Snapshot("B"));
        await Released(second);

        await Assert.That(async () => await Released(first)).Throws<OperationCanceledException>();
        await Assert.That(ShownFolders()).IsEqualTo("B");
        await Assert.That(Builder.Dialogs.Shown).IsEmpty().Because("a cancelled scan isn't an error");
        await Assert.That(Coordinator.IsScanning).IsFalse();
    }
}