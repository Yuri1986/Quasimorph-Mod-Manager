using System.Text.Json;
using System.Text.Json.Serialization;

namespace QMM.Tests.Unit.Storage.WhenSavingJsonFile;

public class ForFailingWrite : JsonFileStoreTestBase
{
    [Test]
    public async Task FailedReplace_KeepsThePreviousFile_AndRemovesTheTemporaryFile()
    {
        var store = Store<SampleDocument>();
        await store.SaveAsync(FilePath, new SampleDocument("Old", 1));
        var previous = ReadFile();
        FileSystem.MoveFault = (_, destination) =>
            destination == FilePath ? new IOException("Simulated crash while replacing the file.") : null;

        await Assert.That(() => store.SaveAsync(FilePath, new SampleDocument("New", 2))).Throws<IOException>();

        await Assert.That(ReadFile()).IsEqualTo(previous);
        await Assert.That(FilesInFolder()).IsEquivalentTo([FilePath]);
    }

    [Test]
    public async Task FailedSerialization_KeepsThePreviousFile()
    {
        await Store<SampleDocument>().SaveAsync(FilePath, new SampleDocument("Old", 1));
        var previous = ReadFile();

        await Assert.That(() => Store<ThrowingDocument>().SaveAsync(FilePath, new ThrowingDocument()))
            .Throws<InvalidOperationException>();

        await Assert.That(ReadFile()).IsEqualTo(previous);
        await Assert.That(FilesInFolder()).IsEquivalentTo([FilePath]);
    }

    /// <summary>
    /// A document whose serialization always fails, through a converter so the failure doesn't depend on how the
    /// serializer reads properties.
    /// </summary>
    [JsonConverter(typeof(FailingConverter))]
    private sealed class ThrowingDocument
    {
        private sealed class FailingConverter : JsonConverter<ThrowingDocument>
        {
            public override ThrowingDocument Read(
                ref Utf8JsonReader reader,
                Type typeToConvert,
                JsonSerializerOptions options) =>
                throw new InvalidOperationException("Simulated failure while deserializing.");

            public override void Write(Utf8JsonWriter writer, ThrowingDocument value, JsonSerializerOptions options) =>
                throw new InvalidOperationException("Simulated failure while serializing.");
        }
    }
}