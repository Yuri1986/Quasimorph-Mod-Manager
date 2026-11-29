namespace QMM.Tests.Unit.Storage.WhenLoadingJsonFile;

public class ForMissingFile : JsonFileStoreTestBase
{
    [Test]
    public async Task ReturnsNull()
    {
        var value = await Store<SampleDocument>().LoadAsync(FilePath);

        await Assert.That(value).IsNull();
    }
}