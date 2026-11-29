using QMM.Tests.Integration.Installation;

namespace QMM.Tests.Integration.ModPrefs.WhenWritingModPrefsOnDisk;

/// <summary>
/// Spec "Writing modprefs.json" on a real file system: backups rotate, writes are atomic, unknown keys stay.
/// </summary>
public class ForBackupsAndAtomicWrite : OnDiskInstallTestBase
{
    [Test]
    public async Task TwelveWrites_KeepTenBackups_AndNoTemporaryFiles()
    {
        Pipeline.WriteModPrefs("""{ "Order": [], "Disabled": [], "Unknown": [1, 2] }""");
        await File.WriteAllTextAsync(Path.Combine(Pipeline.GameDataFolder, "slot_1.dat"), "save");

        for (var i = 0; i < 12; i++)
        {
            await Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Order = [.. prefs.Order, $"Mod{i}"] });
            Pipeline.Clock.Advance(TimeSpan.FromSeconds(1));
        }

        var files = Directory.GetFiles(Pipeline.GameDataFolder).Select(path => Path.GetFileName(path)).ToList();
        await Assert.That(files.Count(file => file.EndsWith(".bak", StringComparison.Ordinal))).IsEqualTo(10);
        await Assert.That(files).Contains("slot_1.dat");
        await Assert.That(files.Count).IsEqualTo(12);
        var prefs = await Pipeline.ModPrefs.LoadAsync();
        await Assert.That(prefs!.Order.Count).IsEqualTo(12);
        await Assert.That(await File.ReadAllTextAsync(Pipeline.ModPrefsFile)).Contains("\"Unknown\"");
        var newestBackup = files.Where(file => file.EndsWith(".bak", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Last();
        await Assert.That(await File.ReadAllTextAsync(Path.Combine(Pipeline.GameDataFolder, newestBackup))).Contains("Mod10");
        await Assert.That(await File.ReadAllTextAsync(Path.Combine(Pipeline.GameDataFolder, newestBackup))).DoesNotContain("Mod11");
    }
}