using System.Text.Json;

namespace QMM.Tests.Unit.Storage.WhenSavingJsonFile;

public class ForNewFile : JsonFileStoreTestBase
{
    [Test]
    public async Task RoundTrips_AndCreatesTheFolder()
    {
        var store = Store<SampleDocument>();

        await store.SaveAsync(FilePath, new SampleDocument("Mod", 3));
        var loaded = await store.LoadAsync(FilePath);

        await Assert.That(loaded).IsEqualTo(new SampleDocument("Mod", 3));
        await Assert.That(FilesInFolder()).IsEquivalentTo([FilePath]);
    }

    [Test]
    public async Task WritesSchemaVersionAsTheFirstProperty()
    {
        await Store<SampleDocument>().SaveAsync(FilePath, new SampleDocument("Mod", 3));

        using var document = JsonDocument.Parse(ReadFile());
        var properties = document.RootElement.EnumerateObject().Select(p => p.Name).ToList();

        await Assert.That(properties).IsEquivalentTo(["schemaVersion", "name", "count"]);
        await Assert.That(properties[0]).IsEqualTo("schemaVersion");
        await Assert.That(document.RootElement.GetProperty("schemaVersion").GetInt32()).IsEqualTo(1);
    }

    [Test]
    public async Task WritesTheCurrentVersion_WhenMigrationsExist()
    {
        await Store<RenamedDocument>(new RenameNameToTitle()).SaveAsync(FilePath, new RenamedDocument("Mod", 2));

        using var document = JsonDocument.Parse(ReadFile());

        await Assert.That(document.RootElement.GetProperty("schemaVersion").GetInt32()).IsEqualTo(2);
        await Assert.That(document.RootElement.GetProperty("title").GetString()).IsEqualTo("Mod");
    }
}