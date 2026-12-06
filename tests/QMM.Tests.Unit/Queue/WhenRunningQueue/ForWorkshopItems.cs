using NSubstitute;

using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.Queue.WhenRunningQueue;

public class ForWorkshopItems : QueueRunnerTestBase
{
    [Test]
    public async Task AcceptanceTestFive_InstallsAsIdAndTitle_AppendsToOrder_AndLeavesTheQueue()
    {
        Pipeline.WriteModPrefs("""{ "Order": ["Existing"], "Disabled": [] }""");
        Publish(3348894966, "Double Backpack Size", "DoubleBackpackSize");
        Queue.With(Entry(3348894966));

        var result = await Runner.RunAsync();

        await Assert.That(result.Installed).IsEquivalentTo(["Double Backpack Size"]);
        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(FileSystem.File.Exists(ModFile("3348894966 Double Backpack Size", "modmanifest.json"))).IsTrue();
        await Assert.That((await Pipeline.ModPrefs.LoadAsync())!.Order).IsEquivalentTo(["Existing", "DoubleBackpackSize"]);
        await Assert.That(Queue.Entries).IsEmpty();
    }

    [Test]
    public async Task TheBaseline_ComesFromTheDetailsReadForThisRun_AndSteamCmdsCopyIsDeleted()
    {
        Publish(3348894966, "Double Backpack Size", "DoubleBackpackSize");
        Queue.With(Entry(3348894966, "Old title"));

        _ = await Runner.RunAsync();

        var state = (await Pipeline.StateStore.LoadAsync())["3348894966 Double Backpack Size"];
        await Assert.That(state.Source).IsEqualTo(new WorkshopModSource(3348894966));
        await Assert.That(state.TimeUpdated).IsEqualTo(Updated);
        await Assert.That(state.Title).IsEqualTo("Double Backpack Size");
        await Assert.That(FileSystem.Directory.Exists(DownloadPath(3348894966))).IsFalse();
    }

    [Test]
    public async Task SeveralItems_AreDownloadedInOneSteamCmdCall()
    {
        Publish(1000001, "One", "One");
        Publish(1000002, "Two", "Two");
        Queue.With(Entry(1000001), Entry(1000002));

        var result = await Runner.RunAsync();

        await Assert.That(result.Installed.Count).IsEqualTo(2);
        await SteamCmd.Received(1).DownloadAsync(
            Arg.Is<IEnumerable<ulong>>(ids => ids.SequenceEqual(new ulong[] { 1000001, 1000002 })),
            Arg.Any<IProgress<string>?>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AcceptanceTestSix_TheDuplicateCheckFires_AgainstAManualMcm()
    {
        // The existing install has both a "<id> <Title>" copy (adopted by its name) and a manual MCM.
        Pipeline.InstallManually("MCM", "Crynano_ModConfigMenu");
        Pipeline.InstallManually("3469678797 Mod Configuration Menu", "Crynano_ModConfigMenu");
        Publish(3469678797, "Mod Configuration Menu", "Crynano_ModConfigMenu");
        Queue.With(Entry(3469678797));

        _ = await Runner.RunAsync();

        var conflict = Pipeline.DuplicateResolver.Conflicts.Single();
        await Assert.That(conflict.UniqueModName).IsEqualTo("Crynano_ModConfigMenu");
        await Assert.That(conflict.TargetFolder).IsEqualTo("3469678797 Mod Configuration Menu");
        await Assert.That(conflict.OtherFolders).IsEquivalentTo(["MCM"]);
    }

    [Test]
    public async Task AManualFolderWithTheSameMod_IsAdopted_WithoutADuplicateCheck()
    {
        Pipeline.InstallManually("MCM", "Crynano_ModConfigMenu");
        Publish(3469678797, "Mod Configuration Menu", "Crynano_ModConfigMenu");
        Queue.With(Entry(3469678797));

        _ = await Runner.RunAsync();

        await Assert.That(Pipeline.DuplicateResolver.Conflicts).IsEmpty();
        await Assert.That((await Pipeline.StateStore.LoadAsync())["MCM"].Source).IsEqualTo(new WorkshopModSource(3469678797));
    }

    [Test]
    public async Task ACancelledDuplicateCheck_KeepsTheEntryQueued_AndDeletesTheDownload()
    {
        Pipeline.InstallManually("MCM", "Crynano_ModConfigMenu");
        await Pipeline.StateStore.SetAsync(new ModStateEntry(
            "MCM", "MCM", "Crynano_ModConfigMenu", new ArchiveModSource("mcm.zip", "ab", Updated), null, Updated));
        Pipeline.DuplicateResolver.Answer = DuplicateResolution.Cancel;
        Publish(3469678797, "Mod Configuration Menu", "Crynano_ModConfigMenu");
        Queue.With(Entry(3469678797));

        var result = await Runner.RunAsync();

        await Assert.That(Pipeline.DuplicateResolver.Conflicts.Single().OtherFolders).IsEquivalentTo(["MCM"]);
        await Assert.That(result.Cancelled).IsEquivalentTo(["Mod Configuration Menu"]);
        await Assert.That(Queue.Entries.Single().Error).IsNull();
        await Assert.That(FileSystem.Directory.Exists(DownloadPath(3469678797))).IsFalse();
        await Assert.That(FileSystem.Directory.Exists(ModPath("3469678797 Mod Configuration Menu"))).IsFalse();
    }

    [Test]
    public async Task AMissingDependency_IsAWarning()
    {
        Publish(3781456854, "Upgradeable Backpacks", "UpgradeableBackpacks", null, "Crynano_ModConfigMenu");
        Queue.With(Entry(3781456854));

        var result = await Runner.RunAsync();

        await Assert.That(result.Installed.Count).IsEqualTo(1);
        await Assert.That(result.Warnings.Any(warning => warning.Contains("Crynano_ModConfigMenu", StringComparison.Ordinal))).IsTrue();
    }

    [Test]
    public async Task AnEmptyQueue_DoesNothing()
    {
        var result = await Runner.RunAsync();

        await Assert.That(result).IsEqualTo(QueueRunResult.Empty);
        await SteamCmd.DidNotReceiveWithAnyArgs().DownloadAsync(default!, default, default);
    }

    [Test]
    public async Task EachStep_IsReported()
    {
        Publish(3348894966, "Double Backpack Size", "DoubleBackpackSize");
        Queue.With(Entry(3348894966));
        var steps = new List<string>();

        _ = await Runner.RunAsync(new SynchronousProgress(steps));

        await Assert.That(steps.Last()).IsEqualTo("Installing Double Backpack Size");
        await Assert.That(steps.Count).IsEqualTo(3);
    }

    private sealed class SynchronousProgress : IProgress<string>
    {
        private readonly List<string> _steps;

        public SynchronousProgress(List<string> steps)
        {
            _steps = steps;
        }

        public void Report(string value) => _steps.Add(value);
    }
}