using QMM.Core.Library.Models;
using QMM.Core.ModPrefs.Exceptions;

namespace QMM.Tests.Unit.LoadOrder.WhenWritingLoadOrder;

/// <summary>
/// Spec acceptance test 8 (saving writes <c>Disabled</c> plus a backup) and clean-up through the real store.
/// </summary>
public class ForModPrefsFile : LoadOrderTestBase
{
    private const string Original = """{ "Order": ["A", "B"], "Disabled": [], "Extra": 1 }""";

    [Test]
    public async Task Saving_WritesOrderAndDisabled_AndABackup()
    {
        Pipeline.WriteModPrefs(Original);

        var result = await Service.SaveAsync(new ModLoadOrder(["B", "A"], ["B"]));

        var file = (await Pipeline.ModPrefs.LoadAsync())!;
        await Assert.That(string.Join(",", file.Order)).IsEqualTo("B,A");
        await Assert.That(string.Join(",", file.Disabled)).IsEqualTo("B");
        await Assert.That(string.Join(",", result!.Disabled)).IsEqualTo("B");
        await Assert.That(Backups().Length).IsEqualTo(1);
        await Assert.That(FileSystem.File.ReadAllText(Backups()[0])).IsEqualTo(Original);
        await Assert.That(FileSystem.File.ReadAllText(Pipeline.ModPrefsFile)).Contains("\"Extra\": 1");
        await Assert.That(Logger.Collector.LatestRecord.Message).IsEqualTo("Saved the load order: B, A (disabled: B)");
    }

    [Test]
    public async Task WithoutGameDataFolder_NothingIsWritten()
    {
        Pipeline.Settings.CurrentValue.GameDataFolder = string.Empty;

        await Assert.That(await Service.SaveAsync(new ModLoadOrder(["A"], []))).IsNull();
        await Assert.That((await Service.CleanUpAsync([])).LoadOrder).IsNull();
        await Assert.That(FileSystem.File.Exists(Pipeline.ModPrefsFile)).IsFalse();
    }

    [Test]
    public async Task CleanUp_RemovesMissingMods_AndSaysWhich()
    {
        Pipeline.WriteModPrefs("""{ "Order": ["A", "Gone", "B"], "Disabled": ["Gone", "Old"] }""");

        var result = await Service.CleanUpAsync([Fixture.Mod("a", "A"), Fixture.Mod("b", "B")]);

        await Assert.That(string.Join(",", result.Removed)).IsEqualTo("Gone,Old");
        var file = (await Pipeline.ModPrefs.LoadAsync())!;
        await Assert.That(string.Join(",", file.Order)).IsEqualTo("A,B");
        await Assert.That(file.Disabled).IsEmpty();
        await Assert.That(Backups().Length).IsEqualTo(1);
    }

    [Test]
    public async Task AnUnreadableFile_IsLeftAlone()
    {
        Pipeline.WriteModPrefs("{ broken");

        await Assert.ThrowsAsync<ModPrefsUnreadableException>(() => Service.SaveAsync(new ModLoadOrder(["A"], [])));
        await Assert.That(FileSystem.File.ReadAllText(Pipeline.ModPrefsFile)).IsEqualTo("{ broken");
    }
}