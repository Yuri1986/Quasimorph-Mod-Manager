using Microsoft.Extensions.Logging.Testing;

using QMM.Core.Queue.Services;

namespace QMM.Tests.Unit.Queue.WhenRemovingFromQueue;

public class ForLogging : QueueTestBase
{
    [Test]
    public async Task AKeyNotInTheQueue_LogsNothing()
    {
        var logger = new FakeLogger<DownloadQueue>();
        using var queue = CreateQueue(logger);
        await queue.AddAsync([Entry(3348894966)]);
        var before = logger.Collector.Count;

        await queue.RemoveAsync(["missing-key"]);

        await Assert.That(logger.Collector.Count).IsEqualTo(before);
        await Assert.That(queue.Entries.Count).IsEqualTo(1);
    }

    [Test]
    public async Task OnlyTheKeysRemoved_AreLogged()
    {
        var logger = new FakeLogger<DownloadQueue>();
        using var queue = CreateQueue(logger);
        await queue.AddAsync([Entry(3348894966)]);
        var key = queue.Entries[0].Key;

        await queue.RemoveAsync([key, "missing-key"]);

        await Assert.That(queue.Entries).IsEmpty();
        await Assert.That(logger.LatestRecord.Message).Contains(key);
        await Assert.That(logger.LatestRecord.Message).DoesNotContain("missing-key");
    }
}