using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.Storage.Exceptions;

namespace QMM.Tests.Unit.Library.WhenScanningModsFolder;

public class ForStateFromNewerQmm : LibraryTestBase
{
    private const string NewerState = """
        { "schemaVersion": 99, "mods": { "MCM": {
          "folder": "MCM", "title": "T", "uniqueModName": "Crynano_ModConfigMenu",
          "source": { "kind": "workshop", "workshopId": 3348894966 },
          "installedAt": "2026-01-02T03:04:05+00:00" } } }
        """;

    [Test]
    public async Task ModsAreDetectedFromFolderNames_AndTheFileIsLeftUntouched()
    {
        CreateMod("MCM", "Crynano_ModConfigMenu");
        CreateMod("3348894966", "DoubleBackpack");
        WriteStateFile(NewerState);
        var logger = new FakeLogger<ModScanner>();

        var mods = await CreateScanner(logger: logger).ScanAsync(ModsFolder);

        await Assert.That(mods.Select(mod => mod.Folder)).IsEquivalentTo(["3348894966", "MCM"]);
        await Assert.That(mods.Single(mod => mod.Folder == "MCM").Source).IsTypeOf<ManualModSource>();
        await Assert.That(mods.Single(mod => mod.Folder == "MCM").State).IsNull();
        await Assert.That(FileSystem.File.ReadAllText(StateFile)).IsEqualTo(NewerState);
        await Assert.That(FileSystem.Directory.GetFiles(FileSystem.Path.GetDirectoryName(StateFile)!).Length).IsEqualTo(1);
        var warning = logger.Collector.GetSnapshot().Single(record => record.Level == LogLevel.Warning);
        await Assert.That(warning.Message)
            .IsEqualTo("state.json was written by a newer QMM; mods are detected from their folder names");
    }

    [Test]
    public async Task RecordingStateStillRefusesToOverwriteTheFile()
    {
        WriteStateFile(NewerState);
        using var store = CreateStateStore();

        await Assert.That(() => store.SetAsync(Entry("Other", new ManualModSource())))
            .Throws<JsonFileVersionTooNewException>();
        await Assert.That(FileSystem.File.ReadAllText(StateFile)).IsEqualTo(NewerState);
    }
}