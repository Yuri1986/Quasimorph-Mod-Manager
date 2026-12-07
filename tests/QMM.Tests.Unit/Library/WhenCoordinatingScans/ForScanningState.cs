namespace QMM.Tests.Unit.Library.WhenCoordinatingScans;

/// <summary>
/// IsScanning covers the whole run, follow-ups included, and changes once each way.
/// </summary>
public class ForScanningState : LibraryScanCoordinatorTestBase
{
    [Test]
    public async Task IsScanning_StaysTrueFromTheFirstStartToTheLastFollowUpsEnd()
    {
        var first = Coordinator.ScanAsync();
        await Assert.That(Coordinator.IsScanning).IsTrue();
        var scan = await Loader.StartedAsync(0);
        var second = Coordinator.ScanAsync();
        scan.Complete(Snapshot("A"));
        var followUp = await Loader.StartedAsync(1);
        await Assert.That(Coordinator.IsScanning).IsTrue();

        var third = Coordinator.ScanAsync();
        followUp.Complete(Snapshot("B"));
        var secondFollowUp = await Loader.StartedAsync(2);
        await Assert.That(Coordinator.IsScanning).IsTrue();
        await Assert.That(ScanningChanges).IsEquivalentTo([true]);

        secondFollowUp.Complete(Snapshot("C"));
        await Task.WhenAll(first, second, third);

        await Assert.That(Coordinator.IsScanning).IsFalse();
        await Assert.That(ScanningChanges).IsEquivalentTo([true, false]);
    }

    [Test]
    public async Task ASecondRun_ChangesIsScanningAgain()
    {
        var first = Coordinator.ScanAsync();
        (await Loader.StartedAsync(0)).Complete(Snapshot("A"));
        await first;
        var second = Coordinator.ScanAsync();
        (await Loader.StartedAsync(1)).Complete(Snapshot("B"));
        await second;

        await Assert.That(ScanningChanges).IsEquivalentTo([true, false, true, false]);
    }
}