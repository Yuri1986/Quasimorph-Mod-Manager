using QMM.Core.Storage.Exceptions;

namespace QMM.Tests.Unit.Storage.WhenSavingJsonFile;

public class ForNewerSchemaVersion : JsonFileStoreTestBase
{
    [Test]
    public async Task IsRefused_AndTheFileIsLeftAlone()
    {
        const string fromTheFuture = """{"schemaVersion":7,"name":"Mod","count":2}""";
        WriteFile(fromTheFuture);

        await Assert.That(() => Store<SampleDocument>().SaveAsync(FilePath, new SampleDocument("Default", 0)))
            .Throws<JsonFileVersionTooNewException>();

        await Assert.That(ReadFile()).IsEqualTo(fromTheFuture);
        await Assert.That(FilesInFolder()).IsEquivalentTo([FilePath]);
    }
}