using QMM.App.Operations.Models;
using QMM.Core.Operations.Models;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.Library.WhenCoordinatingScans;

/// <summary>
/// The entry points: refresh requests from updates and syncs (posted to the UI thread, without the guard), Refresh
/// and the scans staging needs (through the guard) and the startup scan (skipped when the settings are invalid).
/// </summary>
public class ForRefreshRequests : LibraryScanCoordinatorTestBase
{
    [Test]
    public async Task ARefreshRequest_IsPostedToTheUiThread_AndScansWithoutTheGuard()
    {
        Builder.Guard.Decision = GuardDecision.Refused;

        Builder.RefreshRequests.Request();
        await Assert.That(Loader.Loads.Count).IsEqualTo(0).Because("the scan waits for the UI thread");
        await Assert.That(Dispatcher.QueuedCount).IsEqualTo(1);
        Dispatcher.RunQueued();

        // The posted scan's task is discarded, so there is nothing to await: a scripted scan's continuations run inside
        // Complete, so the result has been handed over and IsScanning reset when it returns.
        (await Loader.StartedAsync(0)).Complete(Snapshot("A"));

        await Assert.That(ShownFolders()).IsEqualTo("A");
        await Assert.That(Builder.Guard.Requests).IsEmpty();
        await Assert.That(Coordinator.IsScanning).IsFalse();
    }

    [Test]
    public async Task AfterDispose_ARefreshRequestDoesNothing()
    {
        Coordinator.Dispose();
        Coordinator.Dispose();

        Builder.RefreshRequests.Request();

        await Assert.That(Dispatcher.QueuedCount).IsEqualTo(0);
        await Assert.That(Loader.Loads.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Refresh_AsksTheGuardForTheScanOperation()
    {
        Builder.Guard.Decision = GuardDecision.Refused;

        await Coordinator.RefreshAsync();

        await Assert.That(Builder.Guard.Requests).IsEquivalentTo([Operation.Scan], CollectionOrdering.Matching);
        await Assert.That(Loader.Loads.Count).IsEqualTo(0);
    }

    [Test]
    public async Task AScanThroughTheGuard_AsksForTheGivenOperation_AndScansNothingWhenRefused()
    {
        Builder.Guard.Decision = GuardDecision.Refused;

        await Coordinator.ScanThroughGuardAsync(Operation.EnableDisable);

        await Assert.That(Builder.Guard.Requests).IsEquivalentTo([Operation.EnableDisable], CollectionOrdering.Matching);
        await Assert.That(Loader.Loads.Count).IsEqualTo(0);
    }

    [Test]
    public async Task AScanThroughTheGuard_ScansWhenTheGuardLetsItStart()
    {
        var scan = Coordinator.ScanThroughGuardAsync(Operation.EnableDisable);
        (await Loader.StartedAsync(0)).Complete(Snapshot("A"));
        await Released(scan);

        await Assert.That(ShownFolders()).IsEqualTo("A");
        await Assert.That(Builder.Guard.Requests).IsEquivalentTo([Operation.EnableDisable], CollectionOrdering.Matching);
    }

    [Test]
    public async Task TheStartupScan_WithInvalidSettings_ScansNothingAndShowsNothing()
    {
        Builder.Preflight.InvalidModsFolder = true;

        await Coordinator.LoadOnStartupAsync();

        await Assert.That(Loader.Loads.Count).IsEqualTo(0);
        await Assert.That(Builder.Dialogs.Shown).IsEmpty();
        await Assert.That(Builder.Guard.Requests).IsEmpty();
        await Assert.That(ScanningChanges).IsEmpty();
    }
}