using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Installation.WhenInstallingMod;

/// <summary>
/// Spec acceptance test 5 (install part) and test 2 (install without a game data folder).
/// </summary>
public class ForNewWorkshopMod : InstallTestBase
{
    private static readonly DateTimeOffset Updated = new(2025, 5, 6, 7, 8, 9, TimeSpan.Zero);

    // An install that succeeds with warnings logs each problem once: a failure where it is caught, with its exception,
    // and a warning that has no exception as a warning.
    private List<FakeLogRecord> LoggedProblems() =>
        [.. InstallerLog.Collector.GetSnapshot().Where(record => record.Level >= LogLevel.Warning)];

    [Test]
    public async Task InstallsIntoIdAndTitleFolder_AndRecordsState()
    {
        var source = Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966,
            new Dictionary<string, string> { ["DoubleBackpack.dll"] = "dll", ["data/items.txt"] = "items" });

        var result = await Pipeline.Installer.InstallAsync(source);

        await Assert.That(result.Status).IsEqualTo(ModInstallStatus.Installed);
        await Assert.That(result.Folder).IsEqualTo("3348894966 Double Backpack Size");
        await Assert.That(LoggedTargetReason()).IsEqualTo(nameof(TargetFolderReason.New));
        await Assert.That(FileSystem.File.ReadAllText(ModFile(result.Folder, "data/items.txt"))).IsEqualTo("items");
        var entry = (await Pipeline.StateStore.LoadAsync())[result.Folder];
        await Assert.That(entry).IsEqualTo(new ModStateEntry(
            result.Folder, "Double Backpack Size", "DoubleBackpack", new WorkshopModSource(3348894966), null, FakeClock.DefaultStart));
    }

    [Test]
    public async Task RecordsTheSourcesUpdateTime()
    {
        var source = Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966);
        source.TimeUpdated = Updated;

        var result = await Pipeline.Installer.InstallAsync(source);

        await Assert.That((await Pipeline.StateStore.LoadAsync())[result.Folder].TimeUpdated).IsEqualTo(Updated);
    }

    [Test]
    public async Task AppendsToOrder_Inactive_KeepingUnknownKeys()
    {
        Pipeline.WriteModPrefs("""{ "Order": ["ItemIntelligence"], "Disabled": ["Old"], "Volume": 5 }""");

        var result = await Pipeline.Installer.InstallAsync(Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966));

        var prefs = await Pipeline.ModPrefs.LoadAsync();
        await Assert.That(result.AddedToLoadOrder).IsTrue();
        await Assert.That(prefs!.Order).IsEquivalentTo(["ItemIntelligence", "DoubleBackpack"]);
        await Assert.That(prefs.Disabled).IsEquivalentTo(["Old", "DoubleBackpack"]);
        await Assert.That(FileSystem.File.ReadAllText(Pipeline.ModPrefsFile)).Contains("\"Volume\": 5");
    }

    [Test]
    public async Task ModAlreadyActive_StaysActive()
    {
        Pipeline.WriteModPrefs("""{ "Order": ["DoubleBackpack"], "Disabled": [] }""");

        await Pipeline.Installer.InstallAsync(Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966));

        await Assert.That((await Pipeline.ModPrefs.LoadAsync())!.Disabled).IsEmpty();
    }

    [Test]
    public async Task WithoutGameDataFolder_InstallsAndWarnsAboutTheLoadOrder()
    {
        Pipeline.Settings.CurrentValue.GameDataFolder = null;

        var result = await Pipeline.Installer.InstallAsync(Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966));

        await Assert.That(result.Status).IsEqualTo(ModInstallStatus.Installed);
        await Assert.That(result.AddedToLoadOrder).IsFalse();
        await Assert.That(result.Warnings).Contains(warning => warning.Contains("Game data folder isn't set", StringComparison.Ordinal));
        await Assert.That(FileSystem.Directory.Exists(ModPath(result.Folder))).IsTrue();
        await Assert.That(FileSystem.File.Exists(Pipeline.ModPrefsFile)).IsFalse();
        var problem = LoggedProblems().Single();
        await Assert.That(problem.Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(problem.Message).Contains("Game data folder");
    }

    [Test]
    public async Task UnreadableModPrefs_InstallsAndWarns_WithoutTouchingTheFile()
    {
        Pipeline.WriteModPrefs("{ not json");

        var result = await Pipeline.Installer.InstallAsync(Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966));

        await Assert.That(result.Status).IsEqualTo(ModInstallStatus.Installed);
        await Assert.That(result.AddedToLoadOrder).IsFalse();
        await Assert.That(result.Warnings).Count().IsEqualTo(1);
        await Assert.That(result.Warnings).Contains(warning => warning.Contains("load order", StringComparison.Ordinal));
        await Assert.That(FileSystem.File.ReadAllText(Pipeline.ModPrefsFile)).IsEqualTo("{ not json");
        var problem = LoggedProblems().Single();
        await Assert.That(problem.Level).IsEqualTo(LogLevel.Error);
        await Assert.That(problem.Exception).IsNotNull();
    }

    [Test]
    public async Task MissingDependencies_AreReported()
    {
        Pipeline.InstallManually("MCM", "Crynano_ModConfigMenu");
        var source = Pipeline.Stage("3700000000", "Planner", "Planner", 3700000000, null, "Crynano_ModConfigMenu", "Crynano_QM_ImporterAPI");

        var result = await Pipeline.Installer.InstallAsync(source);

        await Assert.That(result.Warnings).Contains(warning => warning.Contains("Crynano_QM_ImporterAPI", StringComparison.Ordinal));
        await Assert.That(result.Warnings.Any(warning => warning.Contains("Crynano_ModConfigMenu", StringComparison.Ordinal))).IsFalse();
        var problem = LoggedProblems().Single();
        await Assert.That(problem.Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(problem.Message).Contains("Crynano_QM_ImporterAPI");
    }

    [Test]
    public async Task TheSourceIsCleanedUp_AfterTheStateIsRecorded()
    {
        var source = Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966);

        await Pipeline.Installer.InstallAsync(source);

        await Assert.That(source.CleanUpCalls).IsEqualTo(1);
        await Assert.That(FileSystem.Directory.Exists(source.SourceFolder)).IsFalse();
    }

    [Test]
    public async Task EmptyTitle_UsesIdOnlyFolder_AndUniqueModNameAsTitle()
    {
        var result = await Pipeline.Installer.InstallAsync(Pipeline.Stage("3348894966", "DoubleBackpack", string.Empty, 3348894966));

        await Assert.That(result.Folder).IsEqualTo("3348894966");
        await Assert.That((await Pipeline.StateStore.LoadAsync())[result.Folder].Title).IsEqualTo("DoubleBackpack");
    }
}