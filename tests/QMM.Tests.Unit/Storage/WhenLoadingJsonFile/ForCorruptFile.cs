using QMM.Core.Storage.Exceptions;

namespace QMM.Tests.Unit.Storage.WhenLoadingJsonFile;

public class ForCorruptFile : JsonFileStoreTestBase
{
    [Test]
    [Arguments("{ not json", "it isn't valid JSON")]
    [Arguments("[1, 2]", "it isn't a JSON object")]
    [Arguments("""{"name":"Mod","count":2}""", "it has no valid schemaVersion")]
    [Arguments("""{"schemaVersion":"one","name":"Mod"}""", "it has no valid schemaVersion")]
    [Arguments("""{"schemaVersion":0,"name":"Mod"}""", "it has no valid schemaVersion")]
    [Arguments("""{"schemaVersion":1,"name":"Mod","count":"many"}""", "its content doesn't match the expected shape")]
    [Arguments("""{"schemaVersion":1,"schemaVersion":1,"name":"Mod"}""", "it isn't valid JSON")]
    [Arguments("""{"schemaVersion":1,"name":"Mod","name":"Other"}""", "it isn't valid JSON")]
    public async Task MovesItAside_AndReportsWhy(string content, string reason)
    {
        WriteFile(content);

        var exception = await Assert.That(() => Store<SampleDocument>().LoadAsync(FilePath))
            .Throws<JsonFileCorruptException>();

        await Assert.That(exception!.Reason).IsEqualTo(reason);
        await Assert.That(exception.BackupPath).IsEqualTo(FilePath + CorruptSuffix);
        await Assert.That(FileSystem.File.Exists(FilePath)).IsFalse();
        await Assert.That(FileSystem.File.ReadAllText(exception.BackupPath)).IsEqualTo(content);
    }

    [Test]
    public async Task KeepsEarlierBackupsFromTheSameSecond()
    {
        WriteFile("first");
        FileSystem.File.WriteAllText(FilePath + CorruptSuffix, "earlier");

        var exception = await Assert.That(() => Store<SampleDocument>().LoadAsync(FilePath))
            .Throws<JsonFileCorruptException>();

        await Assert.That(exception!.BackupPath).IsEqualTo(FilePath + CorruptSuffix + "_1");
        await Assert.That(FileSystem.File.ReadAllText(FilePath + CorruptSuffix)).IsEqualTo("earlier");
        await Assert.That(FileSystem.File.ReadAllText(exception.BackupPath)).IsEqualTo("first");
    }
}