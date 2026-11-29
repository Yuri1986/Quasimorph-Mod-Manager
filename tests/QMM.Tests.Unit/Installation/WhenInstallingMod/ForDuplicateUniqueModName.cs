using QMM.Core.Installation.Models;

namespace QMM.Tests.Unit.Installation.WhenInstallingMod;

/// <summary>
/// Install path step 4, and spec acceptance test 6: the Workshop copy of Mod Configuration Menu against a manual
/// <c>MCM</c> folder.
/// </summary>
public class ForDuplicateUniqueModName : InstallTestBase
{
    private const string Mcm = "Crynano_ModConfigMenu";

    public ForDuplicateUniqueModName()
    {
        Pipeline.InstallManually("3469678797 Mod Configuration Menu", Mcm);
        Pipeline.InstallManually("MCM", Mcm, new Dictionary<string, string> { ["MCM.dll"] = "1.7.0" });
    }

    [Test]
    public async Task TheUserIsAsked_AboutTheOtherFolder()
    {
        await Pipeline.Installer.InstallAsync(Stage());

        var conflict = Pipeline.DuplicateResolver.Conflicts.Single();
        await Assert.That(conflict.UniqueModName).IsEqualTo(Mcm);
        await Assert.That(conflict.TargetFolder).IsEqualTo("3469678797 Mod Configuration Menu");
        await Assert.That(conflict.OtherFolders).IsEquivalentTo(["MCM"]);
    }

    [Test]
    public async Task Cancel_ChangesNothing()
    {
        Pipeline.DuplicateResolver.Answer = DuplicateResolution.Cancel;
        var source = Stage();

        var result = await Pipeline.Installer.InstallAsync(source);

        await Assert.That(result.Status).IsEqualTo(ModInstallStatus.Cancelled);
        await Assert.That(await Pipeline.StateStore.LoadAsync()).IsEmpty();
        await Assert.That(FileSystem.File.Exists(ModFile("3469678797 Mod Configuration Menu", "MCM.dll"))).IsFalse();
        await Assert.That(FileSystem.Directory.Exists(ModPath("MCM"))).IsTrue();
        await Assert.That(source.CleanUpCalls).IsEqualTo(0);
        await Assert.That(FileSystem.File.Exists(Pipeline.ModPrefsFile)).IsFalse();
    }

    [Test]
    public async Task KeepBoth_InstallsAndLeavesTheOtherFolder()
    {
        Pipeline.DuplicateResolver.Answer = DuplicateResolution.KeepBoth;

        var result = await Pipeline.Installer.InstallAsync(Stage());

        await Assert.That(result.Status).IsEqualTo(ModInstallStatus.Installed);
        await Assert.That(result.ReplacedFolders).IsEmpty();
        await Assert.That(FileSystem.File.ReadAllText(ModFile(result.Folder, "MCM.dll"))).IsEqualTo("1.7.1");
        await Assert.That(FileSystem.Directory.Exists(ModPath("MCM"))).IsTrue();
    }

    [Test]
    public async Task Replace_TrashesTheOtherFolder()
    {
        Pipeline.DuplicateResolver.Answer = DuplicateResolution.Replace;

        var result = await Pipeline.Installer.InstallAsync(Stage());

        await Assert.That(result.ReplacedFolders).IsEquivalentTo(["MCM"]);
        await Assert.That(FileSystem.Directory.Exists(ModPath("MCM"))).IsFalse();
        await Assert.That(Pipeline.SystemTrash.Calls).Contains(ModPath("MCM"));
        await Assert.That((await Pipeline.StateStore.LoadAsync()).Keys).IsEquivalentTo(["3469678797 Mod Configuration Menu"]);
    }

    [Test]
    public async Task ArchiveInstall_AgainstAManualFolder_AsksInsteadOfAdopting()
    {
        Pipeline.InstallManually("ShowHunger", "NBKRedSpy_ShowHunger");

        var result = await Pipeline.Installer.InstallAsync(Pipeline.Stage("archive", "NBKRedSpy_ShowHunger"));

        await Assert.That(result.Folder).IsEqualTo("NBKRedSpy_ShowHunger");
        await Assert.That(Pipeline.DuplicateResolver.Conflicts.Single().OtherFolders).IsEquivalentTo(["ShowHunger"]);
    }

    private Common.Installation.Services.FakeModSource Stage() =>
        Pipeline.Stage("3469678797", Mcm, "Mod Configuration Menu", 3469678797, new Dictionary<string, string> { ["MCM.dll"] = "1.7.1" });
}