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

    private sealed class MigrationFrom : IJsonFileMigration<RenamedDocument>
    {
        public MigrationFrom(int fromVersion)
        {
            FromVersion = fromVersion;
        }

        public int FromVersion { get; }

        public JsonObject Migrate(JsonObject content) => content;
    }
}