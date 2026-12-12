using QMM.Core.ModPrefs.Exceptions;
using QMM.Core.ModPrefs.Models;
using QMM.Core.ModPrefs.Services;
using QMM.Tests.Unit.Installation;

namespace QMM.Tests.Unit.ModPrefs.WhenWritingModPrefs;

/// <summary>
/// Spec "Writing modprefs.json": backup first (keep the last 10), atomic write, unknown keys kept.
/// </summary>
public class ForExistingFile : InstallTestBase
{
    private const string Original = """{ "Order": ["A"], "Disabled": [], "Extra": { "keep": true } }""";

    [Test]
    public async Task UnknownKeys_AreKept()
    {
        Pipeline.WriteModPrefs(Original);

        await Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Order = [.. prefs.Order, "B"] });

        var json = FileSystem.File.ReadAllText(Pipeline.ModPrefsFile);
        await Assert.That(json).Contains("\"keep\": true");
        await Assert.That((await Pipeline.ModPrefs.LoadAsync())!.Order).IsEquivalentTo(["A", "B"]);
    }

    [Test]
    public async Task ABackupOfThePreviousFile_IsMade()
    {
        Pipeline.WriteModPrefs(Original);

        await Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Disabled = ["A"] });

        var backup = FileSystem.Path.Combine(Pipeline.GameDataFolder, "modprefs.json.qmm-20260102-030405.bak");
        await Assert.That(FileSystem.File.ReadAllText(backup)).IsEqualTo(Original);
    }

    [Test]
    public async Task AChange_IsChanged_WithTheWrittenOrder()
    {
        Pipeline.WriteModPrefs(Original);

        var update = await Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Disabled = ["A"] });

        await Assert.That(update.Outcome).IsEqualTo(ModPrefsUpdateOutcome.Changed);
        await Assert.That(update.Result!.Disabled).IsEquivalentTo(["A"]);
    }

    [Test]
    public async Task MissingFile_WithNoChange_IsCreated_AndUnchanged()
    {
        var update = await Pipeline.ModPrefs.UpdateAsync(prefs => prefs);

        await Assert.That(update.Outcome).IsEqualTo(ModPrefsUpdateOutcome.Unchanged);
        await Assert.That(FileSystem.File.Exists(Pipeline.ModPrefsFile)).IsTrue();
    }

    [Test]
    public async Task NoChange_WritesNothing()
    {
        Pipeline.WriteModPrefs(Original);

        var update = await Pipeline.ModPrefs.UpdateAsync(prefs => prefs);

        await Assert.That(update.Outcome).IsEqualTo(ModPrefsUpdateOutcome.Unchanged);
        await Assert.That(update.Result!.Order).IsEquivalentTo(["A"]);

        await Assert.That(FileSystem.File.ReadAllText(Pipeline.ModPrefsFile)).IsEqualTo(Original);
        await Assert.That(FileSystem.Directory.GetFiles(Pipeline.GameDataFolder, "*.bak")).IsEmpty();
    }

    [Test]
    public async Task MissingFile_IsCreated_WithoutABackup()
    {
        var update = await Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Order = ["A"] });

        await Assert.That(update.Outcome).IsEqualTo(ModPrefsUpdateOutcome.Changed);

        await Assert.That((await Pipeline.ModPrefs.LoadAsync())!.Order).IsEquivalentTo(["A"]);
        await Assert.That(FileSystem.Directory.GetFiles(Pipeline.GameDataFolder)).IsEquivalentTo([Pipeline.ModPrefsFile]);
    }

    [Test]
    public async Task NoGameDataFolder_IsNotConfigured_AndWritesNothing()
    {
        Pipeline.Settings.CurrentValue.GameDataFolder = null;

        var update = await Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Order = ["A"] });

        await Assert.That(update.Outcome).IsEqualTo(ModPrefsUpdateOutcome.NotConfigured);
        await Assert.That(update.Result).IsNull();

        await Assert.That(FileSystem.Directory.GetFiles(Pipeline.GameDataFolder)).IsEmpty();
    }

    [Test]
    public async Task UnreadableFile_IsLeftAsItIs()
    {
        Pipeline.WriteModPrefs("{ broken");

        await Assert.ThrowsAsync<ModPrefsUnreadableException>(() =>
            Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Order = ["A"] }));

        await Assert.That(FileSystem.File.ReadAllText(Pipeline.ModPrefsFile)).IsEqualTo("{ broken");
        await Assert.That(FileSystem.Directory.GetFiles(Pipeline.GameDataFolder)).IsEquivalentTo([Pipeline.ModPrefsFile]);
    }

    [Test]
    public async Task FailedReplace_KeepsThePreviousFile_AndRemovesTheTemporaryFile()
    {
        Pipeline.WriteModPrefs(Original);
        FileSystem.MoveFault = (_, destination) =>
            destination == Pipeline.ModPrefsFile ? new IOException("disk full") : null;

        await Assert.ThrowsAsync<IOException>(() => Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Order = ["B"] }));

        await Assert.That(FileSystem.File.ReadAllText(Pipeline.ModPrefsFile)).IsEqualTo(Original);
        await Assert.That(FileSystem.Directory.GetFiles(Pipeline.GameDataFolder, "*qmm-tmp*")).IsEmpty();
    }
}