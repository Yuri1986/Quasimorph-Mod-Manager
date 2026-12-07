using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Queue;

/// <summary>
/// The real download queue on an in-memory <c>&lt;AppData&gt;/queue.json</c>.
/// </summary>
public abstract class QueueTestBase
{
    protected QueueTestBase()
    {
        QueueFile = FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "qmm-queue", "app-data", "queue.json");
        Paths.QueueFile.Returns(QueueFile);
    }

    protected FakeFileSystem FileSystem { get; } = new();

    protected FakeClock Clock { get; } = new();

    protected IAppDataPaths Paths { get; } = Substitute.For<IAppDataPaths>();

    protected string QueueFile { get; }

    protected static QueueEntry Entry(ulong id, string title = "", DateTimeOffset? timeUpdated = null, string? error = null) =>
        new(new WorkshopModSource(id), title, timeUpdated, FakeClock.DefaultStart, error);

    protected DownloadQueue CreateQueue(ILogger<DownloadQueue>? logger = null) =>
        new(new JsonFileStore<QueueDocument>(FileSystem, Clock, new AtomicFileWriter(FileSystem), new FreePathFinder(FileSystem), [], NullLogger<JsonFileStore<QueueDocument>>.Instance), Paths, logger ?? NullLogger<DownloadQueue>.Instance);

    protected DownloadQueue CreateQueue(IJsonFileStore<QueueDocument> store) =>
        new(store, Paths, NullLogger<DownloadQueue>.Instance);

    protected void WriteQueueFile(string json)
    {
        FileSystem.Directory.CreateDirectory(FileSystem.Path.GetDirectoryName(QueueFile)!);
        FileSystem.File.WriteAllText(QueueFile, json);
    }
}