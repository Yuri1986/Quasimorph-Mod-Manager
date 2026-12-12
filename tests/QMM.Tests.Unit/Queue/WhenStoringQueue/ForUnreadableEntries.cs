using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.Core.Queue.Services;

namespace QMM.Tests.Unit.Queue.WhenStoringQueue;

/// <summary>
/// CS-A4: entries without a source (or empty ones) can't be used. They were dropped without a word, and the next change
/// saved the file without them.
/// </summary>
public class ForUnreadableEntries : QueueTestBase
{
    private const string Json = """
        { "schemaVersion": 1, "entries": [
          { "source": { "kind": "workshop", "workshopId": 1 }, "title": "", "addedAt": "2026-01-02T03:04:05+00:00" },
          { "title": "No source", "addedAt": "2026-01-02T03:04:05+00:00" },
          null
        ] }
        """;

    [Test]
    public async Task TheUsableEntriesLoad_AndTheDroppedOnesAreLoggedAndShown()
    {
        WriteQueueFile(Json);
        var logger = new FakeLogger<DownloadQueue>();
        using var queue = CreateQueue(logger);

        await queue.LoadAsync();

        await Assert.That(queue.Entries.Select(entry => entry.WorkshopId)).IsEquivalentTo([(ulong?)1]);
        var warning = logger.Collector.GetSnapshot().Single(record => record.Level == LogLevel.Warning);
        await Assert.That(warning.Message).Contains("2");
        await Assert.That(queue.Problem).Contains("2 entries");
        await Assert.That(queue.Problem).Contains("isn't saved");
    }

    [Test]
    public async Task TheFileIsNeverSavedOver_SoTheDroppedEntriesSurvive()
    {
        WriteQueueFile(Json);
        using var queue = CreateQueue();

        await queue.LoadAsync();
        await queue.AddAsync([Entry(2)]);

        await Assert.That(queue.Entries.Count).IsEqualTo(2);
        await Assert.That(FileSystem.File.ReadAllText(QueueFile)).IsEqualTo(Json);
    }
}