using QMM.Tests.Integration.Installation;

namespace QMM.Tests.Integration.Removal.WhenRemovingOnDisk;

/// <summary>
/// Spec acceptance test 10 on a real file system (the system trash is a recording fake).
/// </summary>
public class ShouldTrashAndCleanModPrefs : OnDiskInstallTestBase
{
    [Test]
    public async Task AfterAnInstall_RemoveUndoesIt()
    {
        Pipeline.WriteModPrefs("""{ "Order": ["Other"], "Disabled": [] }""");
        var installed = await Pipeline.Installer.InstallAsync(
            Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966));
        await Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Disabled = ["DoubleBackpack"] });

        await Pipeline.Remover.RemoveAsync(installed.Folder);

        await Assert.That(Pipeline.SystemTrash.Calls).IsEquivalentTo([ModPath(installed.Folder)]);
        await Assert.That(ModsFolderEntries()).IsEmpty();
        var prefs = await Pipeline.ModPrefs.LoadAsync();
        await Assert.That(prefs!.Order).IsEquivalentTo(["Other"]);
        await Assert.That(prefs.Disabled).IsEmpty();
        await Assert.That(await Pipeline.StateStore.LoadAsync()).IsEmpty();
    }
}