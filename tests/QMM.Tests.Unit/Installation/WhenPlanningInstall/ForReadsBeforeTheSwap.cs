using QMM.Core.Installation.Exceptions;
using QMM.Tests.Common.Installation.Services;

namespace QMM.Tests.Unit.Installation.WhenPlanningInstall;

/// <summary>
/// Steps 1 to 3 only read: a missing mods folder or a read that fails on the file system is a
/// <see cref="ModInstallException" /> naming what couldn't be read, and nothing changes.
/// </summary>
public class ForReadsBeforeTheSwap : InstallTestBase
{
    [Test]
    public async Task AMissingModsFolder_IsAnInstallFailure()
    {
        var source = Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966);
        FileSystem.Directory.Delete(Pipeline.ModsFolder);

        var exception = await Assert.ThrowsAsync<ModInstallException>(() => Pipeline.Planner.PlanAsync(source));

        await Assert.That(exception!.InnerException).IsTypeOf<DirectoryNotFoundException>();
        await Assert.That(exception.Message).IsEqualTo(exception.InnerException!.Message);
    }

    [Test]
    public async Task AnUnlistableModsFolder_NamesTheModsFolder()
    {
        var source = Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966);
        FileSystem.EnumerateDirectoriesFault = path => path == Pipeline.ModsFolder ? new IOException("The device isn't ready.") : null;

        var exception = await Assert.ThrowsAsync<ModInstallException>(() => Pipeline.Planner.PlanAsync(source));

        await Assert.That(exception!.Message).IsEqualTo($"Couldn't read the mods folder {Pipeline.ModsFolder}: The device isn't ready.");
    }

    [Test]
    public async Task AnUnlistableDownload_NamesTheDownload()
    {
        var empty = FileSystem.Path.Combine(Pipeline.StagingFolder, "Empty");
        FileSystem.Directory.CreateDirectory(empty);
        var source = new FakeModSource(FileSystem, empty, "Double Backpack Size", 3348894966);
        FileSystem.EnumerateDirectoriesFault = path => path == empty ? new UnauthorizedAccessException("Access denied.") : null;

        var exception = await Assert.ThrowsAsync<ModInstallException>(() => Pipeline.Planner.PlanAsync(source));

        await Assert.That(exception!.Message).IsEqualTo($"Couldn't read the mod in {empty}: Access denied.");
    }

    [Test]
    public async Task APlan_ChangesNothing()
    {
        Pipeline.InstallManually("Other", "DoubleBackpack");
        var source = Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966);

        _ = await Pipeline.Planner.PlanAsync(source);

        await Assert.That(FileSystem.Directory.GetDirectories(Pipeline.ModsFolder)).IsEquivalentTo([ModPath("Other")]);
        await Assert.That(FileSystem.Directory.Exists(source.SourceFolder)).IsTrue();
        await Assert.That(await Pipeline.StateStore.LoadAsync()).IsEmpty();
        await Assert.That(source.CleanUpCalls).IsEqualTo(0);
    }
}