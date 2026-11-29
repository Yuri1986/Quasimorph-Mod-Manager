namespace QMM.Tests.Unit.Storage.WhenSavingJsonFile;

public class ForExistingFile : JsonFileStoreTestBase
{
    [Test]
    public async Task ReplacesIt_AndLeavesNoTemporaryFile()
    {
        var store = Store<SampleDocument>();
        await store.SaveAsync(FilePath, new SampleDocument("Old", 1));

        await store.SaveAsync(FilePath, new SampleDocument("New", 2));

        await Assert.That(await store.LoadAsync(FilePath)).IsEqualTo(new SampleDocument("New", 2));
        await Assert.That(FilesInFolder()).IsEquivalentTo([FilePath]);
    }
}