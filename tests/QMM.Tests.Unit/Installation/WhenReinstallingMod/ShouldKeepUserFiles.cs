namespace QMM.Tests.Unit.Installation.WhenReinstallingMod;

/// <summary>
/// Spec Rule 3 and acceptance test 7 (through a direct installer call): files the new version doesn't contain stay.
/// </summary>
public class ShouldKeepUserFiles : InstallTestBase
{
    [Test]
    public async Task ConfigFile_SurvivesAReinstall_AndModFilesAreReplaced()
    {
        var first = await Pipeline.Installer.InstallAsync(Stage("1.0"));
        FileSystem.File.WriteAllText(ModFile(first.Folder, "config.txt"), "volume=3");
        FileSystem.Directory.CreateDirectory(ModFile(first.Folder, "settings"));
        FileSystem.File.WriteAllText(ModFile(first.Folder, "settings/keys.ini"), "jump=space");

        var second = await Pipeline.Installer.InstallAsync(Stage("2.0"));

        await Assert.That(second.Folder).IsEqualTo(first.Folder);
        await Assert.That(FileSystem.File.ReadAllText(ModFile(second.Folder, "config.txt"))).IsEqualTo("volume=3");
        await Assert.That(FileSystem.File.ReadAllText(ModFile(second.Folder, "settings/keys.ini"))).IsEqualTo("jump=space");
        await Assert.That(FileSystem.File.ReadAllText(ModFile(second.Folder, "DoubleBackpack.dll"))).IsEqualTo("2.0");
        await Assert.That(second.RestoredUserFiles)
            .IsEquivalentTo(["config.txt", FileSystem.Path.Combine("settings", "keys.ini")]);
    }

    [Test]
    public async Task FilesThatArentConfigLike_AreNotBroughtBack()
    {
        var first = await Pipeline.Installer.InstallAsync(Stage("1.0"));
        FileSystem.File.WriteAllText(ModFile(first.Folder, "OldHelper.dll"), "old");
        FileSystem.File.WriteAllText(ModFile(first.Folder, "Settings.JSON"), "{}");

        var second = await Pipeline.Installer.InstallAsync(Stage("2.0"));

        await Assert.That(FileSystem.File.Exists(ModFile(second.Folder, "OldHelper.dll"))).IsFalse();
        await Assert.That(FileSystem.File.Exists(ModFile(second.Folder, "Settings.JSON"))).IsTrue();
        await Assert.That(second.RestoredUserFiles).IsEquivalentTo(["Settings.JSON"]);
    }

    [Test]
    public async Task NoSwapFoldersAreLeftBehind()
    {
        await Pipeline.Installer.InstallAsync(Stage("1.0"));
        await Pipeline.Installer.InstallAsync(Stage("2.0"));

        await Assert.That(FileSystem.Directory.GetDirectories(Pipeline.ModsFolder).Select(path => FileSystem.Path.GetFileName(path)!))
            .IsEquivalentTo(["3348894966 Double Backpack Size"]);
        await Assert.That(Pipeline.SystemTrash.Calls)
            .IsEquivalentTo([ModPath("3348894966 Double Backpack Size.qmm-old")]);
    }

    [Test]
    public async Task AnUnreadableOldVersion_StillInstalls_AndWarnsThatTheUserFilesStayInTheTrash()
    {
        var first = await Pipeline.Installer.InstallAsync(Stage("1.0"));
        FileSystem.File.WriteAllText(ModFile(first.Folder, "config.txt"), "volume=3");
        var oldPath = ModPath(first.Folder) + ".qmm-old";
        FileSystem.EnumerateFilesFault = path => path == oldPath ? new IOException("The folder is locked.") : null;

        var second = await Pipeline.Installer.InstallAsync(Stage("2.0"));

        await Assert.That(second.Status).IsEqualTo(Core.Installation.Models.ModInstallStatus.Installed);
        await Assert.That(FileSystem.File.ReadAllText(ModFile(second.Folder, "DoubleBackpack.dll"))).IsEqualTo("2.0");
        await Assert.That(second.RestoredUserFiles).IsEmpty();
        await Assert.That(second.Warnings.Single())
            .IsEqualTo("Double Backpack Size is installed, but QMM couldn't bring back your files from the previous version: The folder is locked. The previous version goes to the trash, so you can copy them from there.");
        await Assert.That(Pipeline.SystemTrash.Calls).IsEquivalentTo([oldPath]);
        await Assert.That((await Pipeline.StateStore.LoadAsync()).ContainsKey(second.Folder)).IsTrue();
    }

    private Common.Installation.Services.FakeModSource Stage(string version) =>
        Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966,
            new Dictionary<string, string> { ["DoubleBackpack.dll"] = version });
}