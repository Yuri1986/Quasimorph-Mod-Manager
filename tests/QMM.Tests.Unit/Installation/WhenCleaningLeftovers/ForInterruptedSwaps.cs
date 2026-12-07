using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Installation.WhenCleaningLeftovers;

/// <summary>
/// Spec Rule 2: leftover <c>.qmm-tmp</c> and <c>.qmm-old</c> folders are cleaned up at startup.
/// </summary>
public class ForInterruptedSwaps : InstallTestBase
{
    [Test]
    public async Task UnfinishedCopy_IsDeleted()
    {
        Pipeline.InstallManually("ModA", "ModA");
        Pipeline.InstallManually("ModA.qmm-tmp", "ModA");

        var result = await Pipeline.Cleaner.CleanAsync(Pipeline.ModsFolder);

        await Assert.That(result.DeletedCopies).IsEquivalentTo(["ModA.qmm-tmp"]);
        await Assert.That(FileSystem.Directory.Exists(ModPath("ModA.qmm-tmp"))).IsFalse();
        await Assert.That(FileSystem.Directory.Exists(ModPath("ModA"))).IsTrue();
    }

    [Test]
    public async Task OldVersionNextToItsMod_IsTrashed()
    {
        Pipeline.InstallManually("ModA", "ModA");
        Pipeline.InstallManually("ModA.qmm-old", "ModA");

        var result = await Pipeline.Cleaner.CleanAsync(Pipeline.ModsFolder);

        await Assert.That(result.TrashedOldVersions).IsEquivalentTo(["ModA.qmm-old"]);
        await Assert.That(Pipeline.SystemTrash.Calls).IsEquivalentTo([ModPath("ModA.qmm-old")]);
    }

    [Test]
    public async Task OldVersionWithoutItsMod_IsPutBack()
    {
        Pipeline.InstallManually("ModA.qmm-old", "ModA", new Dictionary<string, string> { ["config.txt"] = "kept" });
        Pipeline.InstallManually("ModA.qmm-tmp", "ModA");

        var result = await Pipeline.Cleaner.CleanAsync(Pipeline.ModsFolder);

        await Assert.That(result.RestoredFolders).IsEquivalentTo(["ModA"]);
        await Assert.That(FileSystem.File.ReadAllText(ModFile("ModA", "config.txt"))).IsEqualTo("kept");
        await Assert.That(FileSystem.Directory.GetDirectories(Pipeline.ModsFolder).Select(path => FileSystem.Path.GetFileName(path)!))
            .IsEquivalentTo(["ModA"]);
    }

    [Test]
    public async Task MissingModsFolder_IsIgnored()
    {
        var result = await Pipeline.Cleaner.CleanAsync(FileSystem.Path.Combine(Pipeline.GameFolder, "nope"));

        await Assert.That(result.DeletedCopies).IsEmpty();
        await Assert.That(result.Failures).IsEmpty();
    }

    [Test]
    public async Task TheFolderWork_RunsOffTheCallersThread()
    {
        Pipeline.InstallManually("ModA.qmm-old", "ModA");
        using var gate = new BlockingGate();
        FileSystem.BeforeDirectoryExists = _ => gate.Wait();

        var returned = await gate.ReturnsWhileClosedAsync(() => Pipeline.Cleaner.CleanAsync(Pipeline.ModsFolder));

        await Assert.That(returned).IsTrue();
        await Assert.That(FileSystem.Directory.Exists(ModPath("ModA"))).IsTrue();
    }
}