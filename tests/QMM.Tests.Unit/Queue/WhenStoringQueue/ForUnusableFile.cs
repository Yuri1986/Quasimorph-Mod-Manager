using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.Core.Queue.Services;

namespace QMM.Tests.Unit.Queue.WhenStoringQueue;

public class ForUnusableFile : QueueTestBase
{
    [Test]
    [Arguments("{ not json")]
    [Arguments("""{ "schemaVersion": 1, "entries": [ { "source": { "kind": "steam" } } ] }""")]
    public async Task ACorruptFile_IsMovedAside_AndTheQueueStartsEmpty(string json)
    {
        WriteQueueFile(json);
        var logger = new FakeLogger<DownloadQueue>();
        using var queue = CreateQueue(logger);

        await queue.LoadAsync();

        await Assert.That(queue.Entries).IsEmpty();
        await Assert.That(queue.Problem).Contains("moved to");
        await Assert.That(FileSystem.File.Exists(QueueFile)).IsFalse();
        await Assert.That(logger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }

    [Test]
    public async Task AFileFromANewerQmm_IsLeftAlone_EvenAfterChanges()
    {
        const string json = """{ "schemaVersion": 99, "entries": [] }""";
        WriteQueueFile(json);
        using var queue = CreateQueue();

        await queue.LoadAsync();
        await queue.AddAsync([Entry(3348894966)]);

        await Assert.That(queue.Problem).Contains("isn't saved");
        await Assert.That(queue.Entries.Count).IsEqualTo(1);
        await Assert.That(FileSystem.File.ReadAllText(QueueFile)).IsEqualTo(json);
    }

    [Test]
    public async Task LoadingTwice_ReadsTheFileOnce()
    {
        using var queue = CreateQueue();
        await queue.LoadAsync();
        WriteQueueFile("""{ "schemaVersion": 1, "entries": [ { "source": { "kind": "workshop", "workshopId": 1 }, "title": "", "addedAt": "2026-01-02T03:04:05+00:00" } ] }""");

        await queue.LoadAsync();

        await Assert.That(queue.Entries).IsEmpty();
    }
}