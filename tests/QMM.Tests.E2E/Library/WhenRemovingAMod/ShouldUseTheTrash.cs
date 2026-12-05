using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Library.WhenRemovingAMod;

/// <summary>
/// Scenario S11, first part (spec "Remove", acceptance test 10): Remove on a selected mod asks for confirmation, sends
/// the folder to the system trash (the Recycle Bin on Windows, the freedesktop trash on Linux, not QMM's fallback
/// folder), takes the mod out of <c>modprefs.json</c> and out of the library, and leaves the other mod alone.
/// No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldUseTheTrash
{
    private const string Folder = "E2E Remove Me";
    private const string UniqueModName = "QMM_E2E_RemoveMe";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task AndTakeTheModOutOfTheLoadOrder()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E Keep", "QMM_E2E_Keep");
        var folder = game.AddMod(Folder, UniqueModName);
        game.WriteSettings(withSteamCmdStub: true);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(2);

        await screens.RemoveAsync(Folder);

        await qmm.WaitUntilAsync(() => Task.FromResult(!Directory.Exists(folder)), "the mod folder to be removed");
        await qmm.WaitUntilAsync(
            () => Task.FromResult(!game.ReadModPrefs().Order.Contains(UniqueModName)),
            $"{UniqueModName} to leave modprefs.json's Order");
        await qmm.WaitGoneAsync($"Library.Mod.{Folder}");
        await Assert.That(await qmm.DialogMessageAsync()).IsNull().Because("QMM says so only when it had to use its fallback folder");
        await Assert.That(machine.TrashHolds(folder)).IsTrue().Because("Remove should use the system trash");
        await Assert.That(game.ReadModPrefs().Order).IsEquivalentTo(["QMM_E2E_Keep"]);
        await Assert.That(Directory.Exists(Path.Combine(game.ModsFolder, "E2E Keep"))).IsTrue();
    }
}