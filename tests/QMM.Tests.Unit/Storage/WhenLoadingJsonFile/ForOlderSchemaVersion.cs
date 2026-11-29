namespace QMM.Tests.Unit.Storage.WhenLoadingJsonFile;

public class ForOlderSchemaVersion : JsonFileStoreTestBase
{
    [Test]
    public async Task RunsTheMigrations_WithoutRewritingTheFile()
    {
        const string versionOne = """{"schemaVersion":1,"name":"Mod","count":2}""";
        WriteFile(versionOne);
        var store = Store<RenamedDocument>(new RenameNameToTitle());

        var loaded = await store.LoadAsync(FilePath);

        await Assert.That(store.CurrentVersion).IsEqualTo(2);
        await Assert.That(loaded).IsEqualTo(new RenamedDocument("Mod", 2));
        await Assert.That(ReadFile()).IsEqualTo(versionOne);
    }
}