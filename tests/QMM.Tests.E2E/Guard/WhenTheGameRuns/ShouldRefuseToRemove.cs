using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Guard.WhenTheGameRuns;

/// <summary>
/// Scenario S12, first part (spec "Rules" 5, acceptance tests 11 and 15): while a fake <c>Quasimorph.exe</c> runs
/// (natively on Windows, under Wine on Linux), Remove shows "Quasimorph is running" and changes nothing; once the game
/// has exited, the same Remove goes through. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldRefuseToRemove
{
    private const string Folder = "E2E Remove Me";
    private const string UniqueModName = "QMM_E2E_RemoveMe";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task UntilTheGameExits()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E Keep", "QMM_E2E_Keep");
        var folder = game.AddMod(Folder, UniqueModName);
        game.WriteSettings(withSteamCmdStub: true);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(2);
        await machine.StartGameAsync();

        await qmm.SelectRowAsync($"Library.Mod.{Folder}");
        await qmm.ClickAsync("Details.Remove");
        await qmm.WaitUntilAsync(
            async () => (await qmm.DialogMessageAsync())?.Contains("Quasimorph is running", StringComparison.Ordinal) == true,
            "the guard's \"Quasimorph is running\" dialog");
        await qmm.ClickAsync("Dialog.Button1");
        await qmm.WaitGoneAsync("Dialog.Message");
        await Assert.That(Directory.Exists(folder)).IsTrue().Because("nothing may change while the game runs");
        await Assert.That(game.ReadModPrefs().Order).Contains(UniqueModName);

        await machine.StopGameAsync();
        await screens.RemoveAsync(Folder);
        await qmm.WaitUntilAsync(() => Task.FromResult(!Directory.Exists(folder)), "the mod folder to be removed after the game exited");
    }
}