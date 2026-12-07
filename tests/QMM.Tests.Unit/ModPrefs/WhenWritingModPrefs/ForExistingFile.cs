using QMM.Core.ModPrefs.Exceptions;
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
    public async Task OnlyTheLastTenBackups_AreKept()
    {
        Pipeline.WriteModPrefs(Original);
        var otherFile = FileSystem.Path.Combine(Pipeline.GameDataFolder, "slot_1.dat");
        FileSystem.File.WriteAllText(otherFile, "save");

        for (var i = 0; i < 12; i++)
        {
            await Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Order = [.. prefs.Order, $"Mod{i}"] });
            Pipeline.Clock.Advance(TimeSpan.FromMinutes(1));
        }

        var backups = FileSystem.Directory.GetFiles(Pipeline.GameDataFolder, "modprefs.json.qmm-*.bak")
            .Select(FileSystem.Path.GetFileName)
            .Order(StringComparer.Ordinal)
            .ToList();
        await Assert.That(backups.Count).IsEqualTo(10);
        await Assert.That(backups[0]).IsEqualTo("modprefs.json.qmm-20260102-030605.bak");
        await Assert.That(FileSystem.File.Exists(otherFile)).IsTrue();
    }

    [Test]
    public async Task AStaleBackupThatCantBeDeleted_DoesntStopTheWrite()
    {
        Pipeline.WriteModPrefs(Original);
        for (var i = 0; i < ModPrefsBackup.BackupsKept; i++)
        {
            FileSystem.File.WriteAllText(
                FileSystem.Path.Combine(Pipeline.GameDataFolder, $"modprefs.json.qmm-20250101-0000{i:00}.bak"),
                Original);
        }

        FileSystem.DeleteFault = path => path.EndsWith(".bak", StringComparison.Ordinal) ? new IOException("Simulated locked backup.") : null;

        await Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Disabled = ["A"] });

        await Assert.That((await Pipeline.ModPrefs.LoadAsync())!.Disabled).IsEquivalentTo(["A"]);
    }

    [Test]
    public async Task TwoWritesInOneSecond_KeepBothBackups()
    {
        Pipeline.WriteModPrefs(Original);

        await Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Order = ["A", "B"] });
        await Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Order = ["A", "B", "C"] });

        await Assert.That(FileSystem.Directory.GetFiles(Pipeline.GameDataFolder, "*.bak").Length).IsEqualTo(2);
    }

    [Test]
    public async Task NoChange_WritesNothing()
    {
        Pipeline.WriteModPrefs(Original);

        await Assert.That(await Pipeline.ModPrefs.UpdateAsync(prefs => prefs)).IsTrue();

        await Assert.That(FileSystem.File.ReadAllText(Pipeline.ModPrefsFile)).IsEqualTo(Original);
        await Assert.That(FileSystem.Directory.GetFiles(Pipeline.GameDataFolder, "*.bak")).IsEmpty();
    }

    [Test]
    public async Task MissingFile_IsCreated_WithoutABackup()
    {
        await Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Order = ["A"] });

        await Assert.That((await Pipeline.ModPrefs.LoadAsync())!.Order).IsEquivalentTo(["A"]);
        await Assert.That(FileSystem.Directory.GetFiles(Pipeline.GameDataFolder)).IsEquivalentTo([Pipeline.ModPrefsFile]);
    }

    [Test]
    public async Task NoGameDataFolder_ReturnsFalse_AndWritesNothing()
    {
        Pipeline.Settings.CurrentValue.GameDataFolder = null;

        await Assert.That(await Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Order = ["A"] })).IsFalse();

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