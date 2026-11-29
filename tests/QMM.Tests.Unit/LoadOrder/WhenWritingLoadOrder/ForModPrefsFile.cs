using Microsoft.Extensions.Logging;

using QMM.Core.LoadOrder.Models;
using QMM.Core.ModPrefs.Exceptions;

namespace QMM.Tests.Unit.LoadOrder.WhenWritingLoadOrder;

/// <summary>
/// Spec acceptance test 8 (disable writes <c>Disabled</c> plus a backup) and the other edits through the real store.
/// </summary>
public class ForModPrefsFile : LoadOrderTestBase
{
    private const string Original = """{ "Order": ["A", "B"], "Disabled": [], "Extra": 1 }""";

    [Test]
    public async Task Disabling_WritesDisabled_AndABackup()
    {
        Pipeline.WriteModPrefs(Original);

        var result = await Service.SetEnabledAsync("B", enabled: false);

        var file = (await Pipeline.ModPrefs.LoadAsync())!;
        await Assert.That(string.Join(",", file.Disabled)).IsEqualTo("B");
        await Assert.That(string.Join(",", result!.Disabled)).IsEqualTo("B");
        await Assert.That(Backups().Length).IsEqualTo(1);
        await Assert.That(FileSystem.File.ReadAllText(Backups()[0])).IsEqualTo(Original);
        await Assert.That(FileSystem.File.ReadAllText(Pipeline.ModPrefsFile)).Contains("\"Extra\": 1");
        await Assert.That(Logger.Collector.LatestRecord.Message).IsEqualTo("Disabled B");
    }

    [Test]
    public async Task EnablingAgain_RemovesItFromDisabled()
    {
        Pipeline.WriteModPrefs("""{ "Order": ["A", "B"], "Disabled": ["B"] }""");

        await Service.SetEnabledAsync("B", enabled: true);

        await Assert.That((await Pipeline.ModPrefs.LoadAsync())!.Disabled).IsEmpty();
        await Assert.That(Logger.Collector.LatestRecord.Message).IsEqualTo("Enabled B");
    }

    [Test]
    public async Task WithoutGameDataFolder_NothingIsWritten()
    {
        Pipeline.Settings.CurrentValue.GameDataFolder = string.Empty;

        await Assert.That(await Service.SetEnabledAsync("B", enabled: false)).IsNull();
        await Assert.That(await Service.MoveAsync("B", "A", LoadOrderPlacement.Before)).IsNull();
        await Assert.That((await Service.AutoSortAsync([])).LoadOrder).IsNull();
        await Assert.That((await Service.CleanUpAsync([])).LoadOrder).IsNull();
        await Assert.That(FileSystem.File.Exists(Pipeline.ModPrefsFile)).IsFalse();
    }

    [Test]
    public async Task Moving_WritesOrder()
    {
        Pipeline.WriteModPrefs(Original);

        var result = await Service.MoveAsync("B", "A", LoadOrderPlacement.Before);

        await Assert.That(string.Join(",", (await Pipeline.ModPrefs.LoadAsync())!.Order)).IsEqualTo("B,A");
        await Assert.That(string.Join(",", result!.Order)).IsEqualTo("B,A");
        await Assert.That(Logger.Collector.LatestRecord.Message).IsEqualTo("Moved B before A, to load position 1");
    }

    [Test]
    public async Task AutoSort_WritesTheSortedOrder()
    {
        var snapshot = Fixture.ObservedMcmOrder();
        Pipeline.WriteModPrefs("""{ "Order": ["DoubleBackpackSize", "blvcknwh1te_QM_MCM_IngameMenu", "Crynano_ModConfigMenu", "ShowHunger"] }""");

        var result = await Service.AutoSortAsync(snapshot.Mods);

        await Assert.That(result.Changed).IsTrue();
        await Assert.That(string.Join(",", (await Pipeline.ModPrefs.LoadAsync())!.Order))
            .IsEqualTo("DoubleBackpackSize,Crynano_ModConfigMenu,blvcknwh1te_QM_MCM_IngameMenu,ShowHunger");
    }

    [Test]
    public async Task AutoSortWithACycle_WritesNothing()
    {
        Pipeline.WriteModPrefs(Original);

        var result = await Service.AutoSortAsync(
            [Fixture.Mod("a", "A", dependencies: ["B"]), Fixture.Mod("b", "B", dependencies: ["A"])]);

        await Assert.That(result.Changed).IsFalse();
        await Assert.That(result.Cycles.Single().ToString()).IsEqualTo("A → B → A");
        await Assert.That(Backups()).IsEmpty();
        await Assert.That(FileSystem.File.ReadAllText(Pipeline.ModPrefsFile)).IsEqualTo(Original);
        await Assert.That(Logger.Collector.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }

    [Test]
    public async Task AnAlreadySortedOrder_IsNotRewritten()
    {
        Pipeline.WriteModPrefs(Original);

        var result = await Service.AutoSortAsync([Fixture.Mod("a", "A"), Fixture.Mod("b", "B")]);

        await Assert.That(result.Changed).IsFalse();
        await Assert.That(Backups()).IsEmpty();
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

        await Assert.ThrowsAsync<ModPrefsUnreadableException>(() => Service.SetEnabledAsync("A", enabled: false));
        await Assert.That(FileSystem.File.ReadAllText(Pipeline.ModPrefsFile)).IsEqualTo("{ broken");
    }
}