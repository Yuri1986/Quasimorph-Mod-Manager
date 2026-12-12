namespace QMM.Tests.Unit.Installation.WhenSwappingModFolder;

/// <summary>
/// The swap's folder copy is synchronous, so it runs off the caller's (UI) thread: the call returns while the copy
/// still runs, and the swap then ends as before.
/// </summary>
public class ShouldNotBlockTheCaller : InstallTestBase
{
    [Test]
    public async Task WhileItCopies()
    {
        var source = Pipeline.WriteMod(FileSystem.Path.Combine(Pipeline.StagingFolder, "New"), "Mod", new Dictionary<string, string> { ["Mod.dll"] = "new" });
        Pipeline.InstallManually("Mod", "Mod", new Dictionary<string, string> { ["Mod.dll"] = "old", ["settings.ini"] = "mine" });
        using var gate = new ManualResetEventSlim();
        FileSystem.BeforeCopy = (_, _) => gate.Wait(TimeSpan.FromSeconds(10));

        var swapping = Pipeline.Swapper.SwapAsync(source, ModPath("Mod"));
        var completedWhenReturned = swapping.IsCompleted;
        gate.Set();
        await swapping;

        await Assert.That(completedWhenReturned).IsFalse();
        await Assert.That(FileSystem.File.ReadAllText(ModFile("Mod", "Mod.dll"))).IsEqualTo("new");
        await Assert.That(FileSystem.File.ReadAllText(ModFile("Mod", "settings.ini"))).IsEqualTo("mine");
        await Assert.That(FileSystem.Directory.Exists(ModPath("Mod") + ".qmm-old")).IsFalse();
    }
}