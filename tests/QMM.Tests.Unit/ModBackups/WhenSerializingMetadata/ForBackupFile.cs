using System.Text.Json;

using QMM.Core.Library.Models;
using QMM.Core.ModBackups.Models;

namespace QMM.Tests.Unit.ModBackups.WhenSerializingMetadata;

/// <summary>
/// The writer and the reader share the format's own options.
/// </summary>
public class ForBackupFile
{
    private static readonly ModBackupFile File = new(
        ModBackupFile.FormatName,
        ModBackupFile.CurrentVersion,
        new DateTimeOffset(2026, 12, 8, 21, 30, 0, TimeSpan.Zero),
        new ModBackupEntry("1 Mod", "Mod", "Mod", new WorkshopModSource(1), null, null));

    [Test]
    public async Task TheFile_HasWebNames_IsIndented_AndLeavesOutNulls()
    {
        var json = JsonSerializer.Serialize(File, ModBackupFile.SerializerOptions);

        await Assert.That(json).Contains("\n  \"format\": \"qmm-mod-backup\"");
        await Assert.That(json).Contains("\"uniqueModName\": \"Mod\"");
        await Assert.That(json).DoesNotContain("timeUpdated");
    }

    [Test]
    public async Task TheFile_ReadsBackEqual()
    {
        var json = JsonSerializer.Serialize(File, ModBackupFile.SerializerOptions);

        await Assert.That(JsonSerializer.Deserialize<ModBackupFile>(json, ModBackupFile.SerializerOptions)).IsEqualTo(File);
    }

    [Test]
    public async Task TheOptions_AreReadOnly()
    {
        await Assert.That(ModBackupFile.SerializerOptions.IsReadOnly).IsTrue();
    }
}