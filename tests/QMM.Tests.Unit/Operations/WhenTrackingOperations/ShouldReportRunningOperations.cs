using QMM.Core.Operations.Services;

namespace QMM.Tests.Unit.Operations.WhenTrackingOperations;

public class ShouldReportRunningOperations
{
    [Test]
    public async Task WhileTheirHandleIsAlive()
    {
        var tracker = new OperationTracker();

        await Assert.That(tracker.IsBusy).IsFalse();
        using (tracker.Begin("Installing 2 mods"))
        {
            using var second = tracker.Begin("Removing a mod");
            await Assert.That(tracker.IsBusy).IsTrue();
            await Assert.That(tracker.Running).IsEquivalentTo(["Installing 2 mods", "Removing a mod"],
                TUnit.Assertions.Enums.CollectionOrdering.Matching);
        }

        await Assert.That(tracker.IsBusy).IsFalse();
        await Assert.That(tracker.Running).IsEmpty();
    }

    [Test]
    public async Task EndingTwice_EndsOnce()
    {
        var tracker = new OperationTracker();
        var changes = 0;
        tracker.Changed += (_, _) => changes++;

        var handle = tracker.Begin("Updating");
        handle.Dispose();
        handle.Dispose();

        await Assert.That(changes).IsEqualTo(2);
    }

    [Test]
    public async Task SameNameTwice_IsTrackedTwice()
    {
        var tracker = new OperationTracker();

        using var first = tracker.Begin("Updating");
        var second = tracker.Begin("Updating");
        second.Dispose();

        await Assert.That(tracker.Running).IsEquivalentTo(["Updating"]);
    }

    [Test]
    public async Task EmptyName_IsRefused()
    {
        var tracker = new OperationTracker();

        await Assert.That(() => tracker.Begin(" ")).Throws<ArgumentException>();
    }
}