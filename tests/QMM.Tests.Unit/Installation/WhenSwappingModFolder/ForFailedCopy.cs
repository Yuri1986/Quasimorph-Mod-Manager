namespace QMM.Tests.Unit.Installation.WhenSwappingModFolder;

/// <summary>
/// The copy next to the target fails or is cancelled part-way: the half copy (<c>.qmm-tmp</c>) is removed and the
/// installed version stays as it was.
/// </summary>
public class ForFailedCopy : InstallTestBase
{
    [Test]
    public async Task AFailure_RemovesTheHalfCopy_AndKeepsTheOldVersion()
    {
        var source = WriteNewVersion();
        Pipeline.InstallManually("Mod", "Mod", new Dictionary<string, string> { ["Mod.dll"] = "old" });
        FileSystem.BeforeCopy = (_, destination) =>
        {
            if (destination.EndsWith("Second.dll", StringComparison.Ordinal))
            {
                throw new IOException("The disk is full.");
            }
        };

        await Assert.ThrowsAsync<IOException>(() => Pipeline.Swapper.SwapAsync(source, ModPath("Mod")));

        await Assert.That(FileSystem.Directory.Exists(ModPath("Mod.qmm-tmp"))).IsFalse();
        await Assert.That(FileSystem.File.ReadAllText(ModFile("Mod", "Mod.dll"))).IsEqualTo("old");
    }

    [Test]
    public async Task ACancel_RemovesTheHalfCopy_AndKeepsTheOldVersion()
    {
        var source = WriteNewVersion();
        Pipeline.InstallManually("Mod", "Mod", new Dictionary<string, string> { ["Mod.dll"] = "old" });
        using var cancellation = new CancellationTokenSource();
        FileSystem.BeforeCopy = (_, _) => cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => Pipeline.Swapper.SwapAsync(source, ModPath("Mod"), cancellation.Token));

        await Assert.That(FileSystem.Directory.Exists(ModPath("Mod.qmm-tmp"))).IsFalse();
        await Assert.That(FileSystem.File.ReadAllText(ModFile("Mod", "Mod.dll"))).IsEqualTo("old");
    }

    private string WriteNewVersion() =>
        Pipeline.WriteMod(
            FileSystem.Path.Combine(Pipeline.StagingFolder, "New"),
            "Mod",
            new Dictionary<string, string> { ["Mod.dll"] = "new", ["Second.dll"] = "new" });
}