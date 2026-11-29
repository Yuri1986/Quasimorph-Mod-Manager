namespace QMM.Tests.Unit.Queue.WhenStoringQueue;

public class ForDuplicates : QueueTestBase
{
    [Test]
    public async Task AnAlreadyQueuedItem_IsReported_AndLeftAsItWas()
    {
        using var queue = CreateQueue();
        await queue.AddAsync([Entry(3348894966, "First", error: "Failed before")]);

        var result = await queue.AddAsync([Entry(3348894966, "Second"), Entry(3469678797)]);

        await Assert.That(result.Added).IsEquivalentTo([Entry(3469678797)]);
        await Assert.That(result.AlreadyQueued).IsEquivalentTo([Entry(3348894966, "Second")]);
        await Assert.That(queue.Entries).IsEquivalentTo([Entry(3348894966, "First", error: "Failed before"), Entry(3469678797)]);
    }

    [Test]
    public async Task TheSameItemTwiceInOneAdd_IsQueuedOnce()
    {
        using var queue = CreateQueue();

        var result = await queue.AddAsync([Entry(1), Entry(1)]);

        await Assert.That(result.Added.Count).IsEqualTo(1);
        await Assert.That(result.AlreadyQueued.Count).IsEqualTo(1);
        await Assert.That(queue.Entries.Count).IsEqualTo(1);
    }
}