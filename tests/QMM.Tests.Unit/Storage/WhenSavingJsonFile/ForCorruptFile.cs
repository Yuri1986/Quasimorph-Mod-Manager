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
}