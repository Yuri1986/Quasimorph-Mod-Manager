using QMM.App.Operations.Models;
using QMM.Core.Operations.Models;

namespace QMM.Tests.Unit.Library.WhenCoordinatingScans;

/// <summary>
/// The entry points: refresh requests from updates and syncs (posted to the UI thread, without the guard), Refresh
/// (through the guard) and the startup scan (skipped when the settings are invalid).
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

        await Assert.That(Builder.Guard.Requests).IsEquivalentTo([Operation.Scan]);
        await Assert.That(Loader.Loads.Count).IsEqualTo(0);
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