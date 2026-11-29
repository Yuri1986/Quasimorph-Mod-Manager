using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.Core.Library.Models;
using QMM.Core.Library.Services;

namespace QMM.Tests.Unit.Library.WhenStoringState;

public class ForHandEditedFile : LibraryTestBase
{
    [Test]
    public async Task TheKeyWins_OverTheEntrysFolderField()
    {
        WriteStateFile("""
            { "schemaVersion": 1, "mods": { "Renamed": {
              "folder": "Original", "title": "T", "uniqueModName": "A",
              "source": { "kind": "workshop", "workshopId": 3348894966 },
              "timeUpdated": "2020-01-01T00:00:00+00:00", "installedAt": "2026-01-02T03:04:05+00:00" } } }
            """);
        using var store = CreateStateStore();

        var entry = (await store.LoadAsync())["Renamed"];

        await Assert.That(entry.Folder).IsEqualTo("Renamed");
        await Assert.That(entry.TimeUpdated).IsEqualTo(new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero));
    }

    [Test]
    public async Task AnEntryWithoutSource_IsIgnored_AndLogged()
    {
        WriteStateFile("""
            { "schemaVersion": 1, "mods": {
              "NoSource": { "folder": "NoSource", "title": "T", "uniqueModName": "A", "installedAt": "2026-01-02T03:04:05+00:00" },
              "Ok": { "folder": "Ok", "uniqueModName": "B", "source": { "kind": "manual" }, "installedAt": "2026-01-02T03:04:05+00:00" } } }
            """);
        var logger = new FakeLogger<ModStateStore>();
        using var store = CreateStateStore(logger);

        var entries = await store.LoadAsync();

        await Assert.That(entries.Keys).IsEquivalentTo(["Ok"]);
        await Assert.That(entries["Ok"].Title).IsEqualTo("Ok");
        await Assert.That(logger.Collector.GetSnapshot().Any(record => record.Level == LogLevel.Warning)).IsTrue();
    }

    [Test]
    [Arguments("{ not json")]
    [Arguments("""{ "schemaVersion": 1, "mods": { "A": { "folder": "A", "source": { "kind": "steam" } } } }""")]
    [Arguments("""{ "schemaVersion": 1, "mods": { "A": { "folder": "A", "source": { "workshopId": 1 } } } }""")]
    [Arguments("""{ "schemaVersion": 1, "mods": [] }""")]
    public async Task ACorruptFile_IsMovedAside_AndGivesNoEntries(string json)
    {
        WriteStateFile(json);
        var logger = new FakeLogger<ModStateStore>();
        using var store = CreateStateStore(logger);

        var entries = await store.LoadAsync();

        await Assert.That(entries).IsEmpty();
        await Assert.That(FileSystem.File.Exists(StateFile)).IsFalse();
        await Assert.That(FileSystem.Directory.GetFiles(FileSystem.Path.GetDirectoryName(StateFile)!).Length).IsEqualTo(1);
        await Assert.That(logger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }

    [Test]
    public async Task SavingAfterACorruptFile_StartsAFreshFile()
    {
        WriteStateFile("{ not json");
        using var store = CreateStateStore();

        await store.SetAsync(Entry("MCM", new ManualModSource()));

        await Assert.That((await store.LoadAsync()).Keys).IsEquivalentTo(["MCM"]);
    }
}