using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.Library.WhenCoordinatingScans;

/// <summary>
/// Clean up mod list runs like a scan: scans requested meanwhile run after it, and it waits for a scan or run in progress.
/// </summary>
public class ForCleanUp : LibraryScanCoordinatorTestBase
{
    [Test]
    public async Task RequestsDuringCleanUp_ShareOneScanAfterIt()
    {
        var work = new TaskCompletionSource();
        var cleanUp = Coordinator.RunExclusiveAsync(() => work.Task);
        await Assert.That(Coordinator.IsScanning).IsTrue();

        Task[] requests = [Coordinator.ScanAsync(), Coordinator.ScanAsync()];
        await Assert.That(Loader.Loads.Count).IsEqualTo(0).Because("Clean up runs");
        work.SetResult();
        var followUp = await Loader.StartedAsync(0);
        await Assert.That(requests.Count(request => request.IsCompleted)).IsEqualTo(0);
        followUp.Complete(Snapshot("A"));
        await Released(cleanUp);
        await Released(Task.WhenAll(requests));

        await Assert.That(Loader.Loads.Count).IsEqualTo(1);
        await Assert.That(ShownFolders()).IsEqualTo("A");
        await Assert.That(Coordinator.IsScanning).IsFalse();
    }

    [Test]
    public async Task ASecondRunWhileOneRuns_WaitsForIt_ThenRunsExclusively()
    {
        var first = new TaskCompletionSource();
        var firstRun = Coordinator.RunExclusiveAsync(() => first.Task);
        var secondStarted = false;
        var secondSawScanning = false;

        var secondRun = Coordinator.RunExclusiveAsync(() =>
        {
            secondStarted = true;
            secondSawScanning = Coordinator.IsScanning;
            return Task.CompletedTask;
        });
        await Assert.That(secondStarted).IsFalse().Because("the first run hasn't ended");

        first.SetResult();
        await Released(firstRun);
        await Released(secondRun);

        await Assert.That(secondStarted).IsTrue();
        await Assert.That(secondSawScanning).IsTrue();
        await Assert.That(Coordinator.IsScanning).IsFalse();
    }

    [Test]
    public async Task ARunWhileAScanRuns_WaitsForTheScan()
    {
        var scan = Coordinator.ScanAsync();
        var running = await Loader.StartedAsync(0);
        var started = false;

        var run = Coordinator.RunExclusiveAsync(() =>
        {
            started = true;
            return Task.CompletedTask;
        });
        await Assert.That(started).IsFalse().Because("the scan hasn't ended");

        running.Complete(Snapshot("A"));
        await Released(scan);
        await Released(run);

        await Assert.That(started).IsTrue();
        await Assert.That(Coordinator.IsScanning).IsFalse();
    }

    [Test]
    public async Task NoRequestDuringCleanUp_ScansNothing()
    {
        await Coordinator.RunExclusiveAsync(() => Task.CompletedTask);

        await Assert.That(Loader.Loads.Count).IsEqualTo(0);
        await Assert.That(ScanningChanges).IsEquivalentTo([true, false], CollectionOrdering.Matching);
    }
}