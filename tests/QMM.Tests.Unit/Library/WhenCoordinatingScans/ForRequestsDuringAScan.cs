namespace QMM.Tests.Unit.Library.WhenCoordinatingScans;

/// <summary>
/// Scans requested while a scan runs share one more scan after it, and each requester returns once that scan finished.
/// </summary>
public class ForRequestsDuringAScan : LibraryScanCoordinatorTestBase
{
    [Test]
    public async Task ARequest_RunsExactlyOneFollowUp()
    {
        var first = Coordinator.ScanAsync();
        var scan = await Loader.StartedAsync(0);
        var second = Coordinator.ScanAsync();
        await Assert.That(Loader.Loads.Count).IsEqualTo(1).Because("the request waits for the running scan");

        scan.Complete(Snapshot("A"));
        var followUp = await Loader.StartedAsync(1);
        await Assert.That(second.IsCompleted).IsFalse().Because("its scan is still running");
        followUp.Complete(Snapshot("B"));
        await first;
        await second;

        await Assert.That(Loader.Loads.Count).IsEqualTo(2);
        await Assert.That(ShownFolders()).IsEqualTo("A,B");
    }

    [Test]
    public async Task ThreeRequests_ShareOneFollowUp_AndAllReturnAfterIt()
    {
        var first = Coordinator.ScanAsync();
        var scan = await Loader.StartedAsync(0);
        Task[] requests = [Coordinator.ScanAsync(), Coordinator.ScanAsync(), Coordinator.ScanAsync()];

        scan.Complete(Snapshot("A"));
        var followUp = await Loader.StartedAsync(1);
        await Assert.That(requests.Count(request => request.IsCompleted)).IsEqualTo(0);
        followUp.Complete(Snapshot("B"));
        await first;
        await Task.WhenAll(requests);

        await Assert.That(Loader.Loads.Count).IsEqualTo(2);
        await Assert.That(ShownFolders()).IsEqualTo("A,B");
    }

    [Test]
    public async Task ARequestDuringTheFollowUp_RunsASecondFollowUp()
    {
        var first = Coordinator.ScanAsync();
        var scan = await Loader.StartedAsync(0);
        var second = Coordinator.ScanAsync();
        scan.Complete(Snapshot("A"));
        var followUp = await Loader.StartedAsync(1);

        var third = Coordinator.ScanAsync();
        followUp.Complete(Snapshot("B"));
        await second;
        var secondFollowUp = await Loader.StartedAsync(2);
        await Assert.That(third.IsCompleted).IsFalse().Because("its scan is the second follow-up");
        secondFollowUp.Complete(Snapshot("C"));
        await first;
        await third;

        await Assert.That(Loader.Loads.Count).IsEqualTo(3);
        await Assert.That(ShownFolders()).IsEqualTo("A,B,C");
    }

    [Test]
    public async Task NoRequest_RunsNoFollowUp()
    {
        var first = Coordinator.ScanAsync();
        (await Loader.StartedAsync(0)).Complete(Snapshot("A"));
        await first;

        await Assert.That(Loader.Loads.Count).IsEqualTo(1);
        await Assert.That(Coordinator.IsScanning).IsFalse();
    }

    [Test]
    public async Task Results_AreHandedOverInOrder_AndNeverConcurrently()
    {
        var first = Coordinator.ScanAsync();
        var scan = await Loader.StartedAsync(0);
        var second = Coordinator.ScanAsync();
        scan.Complete(Snapshot("A"));
        var followUp = await Loader.StartedAsync(1);
        var third = Coordinator.ScanAsync();
        followUp.Complete(Snapshot("B"));
        (await Loader.StartedAsync(2)).Complete(Snapshot("C"));
        await Task.WhenAll(first, second, third);

        await Assert.That(ShownFolders()).IsEqualTo("A,B,C");
        await Assert.That(Loader.MostRunningAtOnce).IsEqualTo(1);
        await Assert.That(ShownConcurrently).IsFalse();
    }
}