using QMM.Core.Storage.Exceptions;

namespace QMM.Tests.Unit.Storage.WhenLoadingJsonFile;

public class ForNewerSchemaVersion : JsonFileStoreTestBase
{
    [Test]
    public async Task IsRefused_AndTheFileIsLeftAlone()
    {
        const string fromTheFuture = """{"schemaVersion":7,"name":"Mod","count":2}""";
        WriteFile(fromTheFuture);

        var exception = await Assert.That(() => Store<SampleDocument>().LoadAsync(FilePath))
            .Throws<JsonFileVersionTooNewException>();

        await Assert.That(exception!.FoundVersion).IsEqualTo(7);
        await Assert.That(exception.SupportedVersion).IsEqualTo(1);
        await Assert.That(ReadFile()).IsEqualTo(fromTheFuture);
        await Assert.That(FilesInFolder()).IsEquivalentTo([FilePath]);
    }
}