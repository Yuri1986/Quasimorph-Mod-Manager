using QMM.Core.Installation.Exceptions;

namespace QMM.Tests.Unit.Installation.WhenSwappingModFolder;

/// <summary>
/// A <c>.qmm-old</c> left by an interrupted swap sits next to an existing target. It is trashed first; when that fails
/// the swap stops with an error naming it, before anything is copied or renamed.
/// </summary>
public class ForLeftoverOldVersion : InstallTestBase
{
    [Test]
    public async Task IsTrashed_AndTheSwapGoesOn()
    {
        var source = Pipeline.WriteMod(FileSystem.Path.Combine(Pipeline.StagingFolder, "New"), "Mod", new Dictionary<string, string> { ["Mod.dll"] = "new" });
        Pipeline.InstallManually("Mod", "Mod", new Dictionary<string, string> { ["Mod.dll"] = "old" });
        Pipeline.InstallManually("Mod.qmm-old", "Mod", new Dictionary<string, string> { ["Mod.dll"] = "older" });

        await Pipeline.Swapper.SwapAsync(source, ModPath("Mod"));

        await Assert.That(FileSystem.File.ReadAllText(ModFile("Mod", "Mod.dll"))).IsEqualTo("new");
        await Assert.That(FileSystem.Directory.Exists(ModPath("Mod.qmm-old"))).IsFalse();
    }

    [Test]
    public async Task ThatCannotBeTrashed_StopsTheSwap_NamingIt_AndChangesNothing()
    {
        var source = Pipeline.WriteMod(FileSystem.Path.Combine(Pipeline.StagingFolder, "New"), "Mod", new Dictionary<string, string> { ["Mod.dll"] = "new" });
        Pipeline.InstallManually("Mod", "Mod", new Dictionary<string, string> { ["Mod.dll"] = "old" });
        Pipeline.InstallManually("Mod.qmm-old", "Mod", new Dictionary<string, string> { ["Mod.dll"] = "older" });
        var oldPath = ModPath("Mod.qmm-old");
        FileSystem.DirectoryDeleteFault = path => path == oldPath ? new IOException("A file is in use.") : null;

        var exception = await Assert.ThrowsAsync<IOException>(() => Pipeline.Swapper.SwapAsync(source, ModPath("Mod")));

        await Assert.That(exception!.Message).Contains(oldPath);
        await Assert.That(exception.Message).Contains("A file is in use.");
        await Assert.That(FileSystem.File.ReadAllText(ModFile("Mod", "Mod.dll"))).IsEqualTo("old");
        await Assert.That(FileSystem.File.ReadAllText(ModFile("Mod.qmm-old", "Mod.dll"))).IsEqualTo("older");
        await Assert.That(FileSystem.Directory.Exists(ModPath("Mod.qmm-tmp"))).IsFalse();
    }

    [Test]
    public async Task ThatCannotBeTrashed_FailsTheInstall_NamingIt()
    {
        var first = await Pipeline.Installer.InstallAsync(Stage("1.0"));
        var oldPath = ModPath(first.Folder + ".qmm-old");
        FileSystem.Directory.CreateDirectory(oldPath);
        FileSystem.DirectoryDeleteFault = path => path == oldPath ? new IOException("A file is in use.") : null;

        var exception = await Assert.ThrowsAsync<ModInstallException>(() => Pipeline.Installer.InstallAsync(Stage("2.0")));

        await Assert.That(exception!.Message).Contains($"{oldPath} is left over from an earlier install");
        await Assert.That(FileSystem.File.ReadAllText(ModFile(first.Folder, "DoubleBackpack.dll"))).IsEqualTo("1.0");
    }

    private Common.Installation.Services.FakeModSource Stage(string version) =>
        Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966,
            new Dictionary<string, string> { ["DoubleBackpack.dll"] = version });
}