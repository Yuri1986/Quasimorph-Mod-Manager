using System.Text.Json.Nodes;

using QMM.Core.Storage.Abstractions;

namespace QMM.Tests.Unit.Storage.WhenCreatingJsonFileStore;

public class ForMigrationsWithGap : JsonFileStoreTestBase
{
    [Test]
    public async Task IsRejected()
    {
        await Assert.That(() => Store<RenamedDocument>(new MigrationFrom(2))).Throws<ArgumentException>();
    }

    private sealed class MigrationFrom(int fromVersion) : IJsonFileMigration<RenamedDocument>
    {
        public int FromVersion => fromVersion;

        public JsonObject Migrate(JsonObject content) => content;
    }
}