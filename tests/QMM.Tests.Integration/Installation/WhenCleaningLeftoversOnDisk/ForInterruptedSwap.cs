namespace QMM.Tests.Integration.Installation.WhenCleaningLeftoversOnDisk;

/// <summary>
/// Spec Rule 2: leftovers of a swap that stopped part way are cleaned up at the next start.
/// </summary>
public class ForInterruptedSwap : OnDiskInstallTestBase
{
    [Test]
    public async Task StoppedBetweenTheRenames_PutsTheOldVersionBack()
    {
        Pipeline.InstallManually("ModA.qmm-old", "ModA", new Dictionary<string, string> { ["config.txt"] = "kept" });
        Pipeline.InstallManually("ModA.qmm-tmp", "ModA");
        Pipeline.InstallManually("ModB", "ModB");
        Pipeline.InstallManually("ModB.qmm-old", "ModB");

        var result = await Pipeline.Cleaner.CleanAsync(Pipeline.ModsFolder);

        await Assert.That(result.RestoredFolders).IsEquivalentTo(["ModA"]);
        await Assert.That(result.DeletedCopies).IsEquivalentTo(["ModA.qmm-tmp"]);
        await Assert.That(result.TrashedOldVersions).IsEquivalentTo(["ModB.qmm-old"]);
        await Assert.That(ModsFolderEntries()).IsEquivalentTo(["ModA", "ModB"]);
        await Assert.That(await File.ReadAllTextAsync(ModFile("ModA", "config.txt"))).IsEqualTo("kept");
    }
}