namespace QMM.Tests.Unit.Queue.WhenStoringQueue;

public class ForUnknownKey : QueueTestBase
{
    [Test]
    public async Task MarkingAnEntryThatIsntQueued_NeitherSavesNorRaisesChanged()
    {
        using var queue = CreateQueue();
        await queue.AddAsync([Entry(1)]);
        FileSystem.File.Delete(QueueFile);
        var raised = 0;
        queue.Changed += (_, _) => raised++;

        await queue.MarkFailedAsync(Entry(2).Key, "x");
        await queue.MarkQueuedAsync(Entry(2).Key);

        await Assert.That(raised).IsEqualTo(0);
        await Assert.That(FileSystem.File.Exists(QueueFile)).IsFalse();
        await Assert.That(queue.Entries).IsEquivalentTo([Entry(1)]);
    }

    [Test]
    public async Task MarkingBeforeTheQueueWasRead_StillRaisesChangedForTheRead()
    {
        using (var first = CreateQueue())
        {
            await first.AddAsync([Entry(1)]);
        }

        using var queue = CreateQueue();
        var raised = 0;
        queue.Changed += (_, _) => raised++;

        await queue.MarkFailedAsync(Entry(2).Key, "x");

        await Assert.That(raised).IsEqualTo(1);
        await Assert.That(queue.Entries).IsEquivalentTo([Entry(1)]);
    }

    [Test]
    public async Task ClearingAnEmptyQueue_StillSavesAndRaisesChanged()
    {
        using var queue = CreateQueue();
        await queue.ClearAsync();
        FileSystem.File.Delete(QueueFile);
        var raised = 0;
        queue.Changed += (_, _) => raised++;

        await queue.ClearAsync();

        await Assert.That(raised).IsEqualTo(1);
        await Assert.That(FileSystem.File.Exists(QueueFile)).IsTrue();
    }
}