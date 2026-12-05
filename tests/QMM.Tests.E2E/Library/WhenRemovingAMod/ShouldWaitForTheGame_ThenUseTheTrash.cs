using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.Library.WhenRemovingAMod;

/// <summary>
/// Linux confirmation flows 4 and 5 (plan 130, spec "Guard" and "Remove"): while the fake game runs under Wine, Remove
/// shows "Quasimorph is running" and changes nothing; after it exits, Remove sends the folder to the real freedesktop
/// trash in the home folder (<c>gio trash</c>) and takes the mod out of <c>modprefs.json</c> in the Wine prefix.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldWaitForTheGame_ThenUseTheTrash
{
    private const string Folder = "E2E Remove Me";
    private const string UniqueModName = "QMM_E2E_RemoveMe";

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("LinuxConfirmation")]
    [RunOn(OS.Linux)]
    public async Task OnLinux()
    {
        using var rig = new LinuxConfirmationRig();
        rig.Game.AddMod("E2E Keep", "QMM_E2E_Keep");
        var folder = rig.Game.AddMod(Folder, UniqueModName);
        rig.WriteSettings(withSteamCmdStub: true);
        rig.StartGameUnderWine();
        await rig.WaitForGameAsync();
        await rig.StartAsync();
        await rig.WaitForLibraryAsync(2);

        await rig.Desktop.ClickAsync($"Library.Mod.{Folder}", TimeSpan.FromSeconds(60));
        await rig.Desktop.ClickAsync("Details.Remove");
        await Assert.That(await rig.Desktop.ReadTextAsync("Dialog.Message")).Contains("Quasimorph is running");
        await rig.Desktop.ClickAsync("Dialog.Button1");
        await Assert.That(Directory.Exists(folder)).IsTrue().Because("nothing may change while the game runs");

        rig.StopGame();
        await AtSpiDesktop.WaitUntilAsync(() => Task.FromResult(!rig.GameIsRunning()), "the fake game to exit");
        await rig.Desktop.ClickAsync("Details.Remove");
        await Assert.That(await rig.Desktop.ReadTextAsync("Dialog.Button1")).IsEqualTo("Remove");
        await rig.Desktop.ClickAsync("Dialog.Button1");

        await AtSpiDesktop.WaitUntilAsync(() => Task.FromResult(!Directory.Exists(folder)), "the mod folder to be removed");
        await AtSpiDesktop.WaitUntilAsync(
            () => Task.FromResult(!rig.Game.ReadModPrefs().Order.Contains(UniqueModName)),
            $"{UniqueModName} to leave modprefs.json's Order");
        var trashed = Directory.Exists(rig.Heroic.TrashFiles)
            ? Directory.EnumerateDirectories(rig.Heroic.TrashFiles, Folder + "*").ToList()
            : [];
        await Assert.That(trashed).IsNotEmpty().Because("Remove should use the freedesktop trash, not QMM's fallback folder");
        await Assert.That(rig.Game.ReadModPrefs().Order).IsEquivalentTo(["QMM_E2E_Keep"]);
    }
}