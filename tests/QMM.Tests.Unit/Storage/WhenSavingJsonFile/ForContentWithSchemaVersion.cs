namespace QMM.Tests.Unit.Storage.WhenSavingJsonFile;

public class ForContentWithSchemaVersion : JsonFileStoreTestBase
{
    [Test]
    public async Task IsRejected()
    {
        await Assert.That(() => Store<DocumentWithVersion>().SaveAsync(FilePath, new DocumentWithVersion(3)))
            .Throws<InvalidOperationException>();

        await Assert.That(FileSystem.File.Exists(FilePath)).IsFalse();
    }

    private sealed record DocumentWithVersion(int SchemaVersion);
}