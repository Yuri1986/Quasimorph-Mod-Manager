using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.Storage.Abstractions;

namespace QMM.Tests.Unit.Queue.WhenStoringQueue;

/// <summary>
/// CS-A4: entries without a source (or empty ones) can't be used. They were dropped without a word, and the next change
/// saved the file without them; then the file was never saved again, so a restart never recovered. Now the original is
/// copied aside first and the usable entries are saved.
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

    private string BackupFile => QueueFile + ".corrupt-20260102T030405Z";

    [Test]
    public async Task TheUsableEntriesLoad_AndOneWarningAndTheNoteNameTheCountAndTheCopy()
    {
        WriteQueueFile(Json);
        var logger = new FakeLogger<DownloadQueue>();
        using var queue = CreateQueue(logger);

        await queue.LoadAsync();

        await Assert.That(queue.Entries.Select(entry => entry.WorkshopId)).IsEquivalentTo([(ulong?)1]);
        var warning = logger.Collector.GetSnapshot().Single(record => record.Level >= LogLevel.Warning);
        await Assert.That(warning.Message).Contains("2 entries");
        await Assert.That(warning.Message).Contains(BackupFile);
        await Assert.That(queue.Problem).Contains("2 entries");
        await Assert.That(queue.Problem).Contains(BackupFile);
    }

    [Test]
    public async Task TheOriginalIsKeptAside_AndTheUsableEntriesAreSaved()
    {
        WriteQueueFile(Json);
        using var queue = CreateQueue();

        await queue.LoadAsync();
        await queue.AddAsync([Entry(2)]);

        await Assert.That(FileSystem.File.ReadAllText(BackupFile)).IsEqualTo(Json);
        using var restarted = CreateQueue();
        await restarted.LoadAsync();
        await Assert.That(restarted.Entries.Select(entry => entry.WorkshopId)).IsEquivalentTo(new ulong?[] { 1, 2 });
        await Assert.That(restarted.Problem).IsNull();
    }

    [Test]
    public async Task WithoutTheCopy_TheFileIsNeverSavedOver()
    {
        var store = Substitute.For<IJsonFileStore<QueueDocument>>();
        store.LoadAsync(QueueFile, Arg.Any<CancellationToken>()).Returns(new QueueDocument([Entry(1), null!]));
        store.CopyAside(QueueFile).Returns(_ => throw new IOException("The disk is full."));
        using var queue = CreateQueue(store);

        await queue.LoadAsync();
        await queue.AddAsync([Entry(2)]);

        await Assert.That(queue.Entries.Count).IsEqualTo(2);
        await Assert.That(queue.Problem).Contains("1 entries");
        await Assert.That(queue.Problem).Contains("The disk is full.");
        await store.DidNotReceiveWithAnyArgs().SaveAsync(default!, default!, default);
    }
}