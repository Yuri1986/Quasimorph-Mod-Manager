using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.Core.Storage.Services;

namespace QMM.Tests.Unit.Storage.WhenSavingJsonFile;

public class ForCorruptFile : JsonFileStoreTestBase
{
    [Test]
    public async Task MovesItAsideFirst()
    {
        WriteFile("{ not json");
        var store = Store<SampleDocument>();

        await store.SaveAsync(FilePath, new SampleDocument("Mod", 1));

        await Assert.That(await store.LoadAsync(FilePath)).IsEqualTo(new SampleDocument("Mod", 1));
        await Assert.That(FileSystem.File.ReadAllText(FilePath + CorruptSuffix)).IsEqualTo("{ not json");
    }

    [Test]
    public async Task LogsAWarning_WithTheBackupPath()
    {
        WriteFile("{ not json");
        var logger = new FakeLogger<JsonFileStore<SampleDocument>>();
        var store = Store(logger);

        await store.SaveAsync(FilePath, new SampleDocument("Mod", 1));

        var record = logger.LatestRecord;
        await Assert.That(record.Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(record.Message).Contains(FilePath + CorruptSuffix);
        await Assert.That(record.Exception).IsNotNull();
    }
}