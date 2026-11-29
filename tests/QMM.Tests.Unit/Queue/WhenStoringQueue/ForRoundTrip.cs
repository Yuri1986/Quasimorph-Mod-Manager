namespace QMM.Tests.Unit.Queue.WhenStoringQueue;

public class ForRoundTrip : QueueTestBase
{
    [Test]
    public async Task AddedEntries_SurviveARestart()
    {
        using (var queue = CreateQueue())
        {
            await queue.AddAsync([Entry(3348894966, "Double Backpack Size", FakeTime), Entry(3469678797)]);
        }

        using var restarted = CreateQueue();
        await restarted.LoadAsync();

        await Assert.That(restarted.Entries).IsEquivalentTo(
            [Entry(3348894966, "Double Backpack Size", FakeTime), Entry(3469678797)]);
        await Assert.That(restarted.Problem).IsNull();
    }

    [Test]
    public async Task TheFile_HasSchemaVersionAndTheWorkshopKind()
    {
        using var queue = CreateQueue();

        await queue.AddAsync([Entry(3348894966, "Double Backpack Size")]);

        var json = FileSystem.File.ReadAllText(QueueFile);
        await Assert.That(json.IndexOf("\"schemaVersion\": 1", StringComparison.Ordinal))
            .IsBetween(0, json.IndexOf("\"entries\"", StringComparison.Ordinal));
        await Assert.That(json).Contains("\"kind\": \"workshop\"");
        await Assert.That(json).Contains("\"workshopId\": 3348894966");
    }

    [Test]
    public async Task AMissingFile_IsAnEmptyQueue()
    {
        using var queue = CreateQueue();

        await queue.LoadAsync();

        await Assert.That(queue.Entries).IsEmpty();
        await Assert.That(FileSystem.File.Exists(QueueFile)).IsFalse();
    }

    [Test]
    public async Task RemoveClearAndMarks_AreSaved()
    {
        using (var queue = CreateQueue())
        {
            await queue.AddAsync([Entry(1), Entry(2), Entry(3)]);
            await queue.RemoveAsync([Entry(1).Key]);
            await queue.MarkFailedAsync(Entry(2).Key, "No workshop depot defined");
        }

        using (var restarted = CreateQueue())
        {
            await restarted.LoadAsync();
            await Assert.That(restarted.Entries).IsEquivalentTo([Entry(2, error: "No workshop depot defined"), Entry(3)]);
            await restarted.MarkQueuedAsync(Entry(2).Key);
            await Assert.That(restarted.Entries[0].Error).IsNull();
            await restarted.ClearAsync();
        }

        using var cleared = CreateQueue();
        await cleared.LoadAsync();
        await Assert.That(cleared.Entries).IsEmpty();
    }

    [Test]
    public async Task EveryChange_RaisesChanged()
    {
        using var queue = CreateQueue();
        var raised = 0;
        queue.Changed += (_, _) => raised++;

        await queue.AddAsync([Entry(1)]);
        await queue.MarkFailedAsync(Entry(1).Key, "x");
        await queue.RemoveAsync([Entry(1).Key]);

        await Assert.That(raised).IsEqualTo(3);
    }

    private static readonly DateTimeOffset FakeTime = new(2025, 6, 7, 8, 9, 10, TimeSpan.Zero);
}