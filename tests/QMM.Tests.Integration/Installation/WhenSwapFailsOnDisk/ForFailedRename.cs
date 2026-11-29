using QMM.Core.Installation.Exceptions;

namespace QMM.Tests.Integration.Installation.WhenSwapFailsOnDisk;

/// <summary>
/// Spec Rule 2: a failure mid-swap leaves the old folder intact and no swap folders behind.
/// </summary>
public class ForFailedRename : OnDiskInstallTestBase
{
    private const string Folder = "3348894966 Double Backpack Size";

    [Test]
    [Arguments(".qmm-tmp", "")]
    [Arguments("", ".qmm-old")]
    public async Task OldVersion_IsIntact(string failingSourceSuffix, string failingDestinationSuffix)
    {
        await Pipeline.Installer.InstallAsync(Stage("1.0"));
        await File.WriteAllTextAsync(ModFile(Folder, "config.txt"), "volume=3");
        var stateBefore = await Pipeline.StateStore.LoadAsync();
        FileSystem.MoveFault = (source, destination) =>
            source == ModPath(Folder) + failingSourceSuffix && destination == ModPath(Folder) + failingDestinationSuffix
                ? new IOException("The folder is in use.")
                : null;
        var update = Stage("2.0");

        var exception = await Assert.ThrowsAsync<ModInstallException>(() => Pipeline.Installer.InstallAsync(update));

        await Assert.That(exception!.Message).Contains("in use");
        await Assert.That(await File.ReadAllTextAsync(ModFile(Folder, "DoubleBackpack.dll"))).IsEqualTo("1.0");
        await Assert.That(await File.ReadAllTextAsync(ModFile(Folder, "config.txt"))).IsEqualTo("volume=3");
        await Assert.That(ModsFolderEntries()).IsEquivalentTo([Folder]);
        await Assert.That((await Pipeline.StateStore.LoadAsync())[Folder]).IsEqualTo(stateBefore[Folder]);
        await Assert.That(update.CleanUpCalls).IsEqualTo(0);
        await Assert.That(Directory.Exists(update.SourceFolder)).IsTrue();
    }

    [Test]
    public async Task FirstInstall_LeavesNothingBehind()
    {
        FileSystem.MoveFault = (_, destination) => destination == ModPath(Folder) ? new IOException("The folder is in use.") : null;

        await Assert.ThrowsAsync<ModInstallException>(() => Pipeline.Installer.InstallAsync(Stage("1.0")));

        await Assert.That(ModsFolderEntries()).IsEmpty();
        await Assert.That(await Pipeline.StateStore.LoadAsync()).IsEmpty();
        await Assert.That(File.Exists(Pipeline.ModPrefsFile)).IsFalse();
    }

    private Common.Installation.Services.FakeModSource Stage(string version) =>
        Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966,
            new Dictionary<string, string> { ["DoubleBackpack.dll"] = version });
}