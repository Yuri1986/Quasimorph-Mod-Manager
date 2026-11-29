namespace QMM.Tests.Integration.Installation.WhenReinstallingOnDisk;

/// <summary>
/// Spec acceptance test 7 (through a direct installer call) and Rule 3, on a real file system.
/// </summary>
public class ShouldKeepConfigFile : OnDiskInstallTestBase
{
    [Test]
    public async Task ConfigTxt_SurvivesTheUpdate_AndTheNewVersionIsInPlace()
    {
        var first = await Pipeline.Installer.InstallAsync(Stage("1.0"));
        await File.WriteAllTextAsync(ModFile(first.Folder, "config.txt"), "volume=3");

        var second = await Pipeline.Installer.InstallAsync(Stage("2.0"));

        await Assert.That(await File.ReadAllTextAsync(ModFile(second.Folder, "config.txt"))).IsEqualTo("volume=3");
        await Assert.That(await File.ReadAllTextAsync(ModFile(second.Folder, "DoubleBackpack.dll"))).IsEqualTo("2.0");
        await Assert.That(second.RestoredUserFiles).IsEquivalentTo(["config.txt"]);
        await Assert.That(ModsFolderEntries()).IsEquivalentTo(["3348894966 Double Backpack Size"]);
    }

    private Common.Installation.Services.FakeModSource Stage(string version) =>
        Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966,
            new Dictionary<string, string> { ["DoubleBackpack.dll"] = version, ["data/items.txt"] = version });
}