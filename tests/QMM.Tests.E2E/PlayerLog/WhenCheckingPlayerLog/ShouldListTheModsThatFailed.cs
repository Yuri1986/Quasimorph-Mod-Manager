using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.PlayerLog.WhenCheckingPlayerLog;

/// <summary>
/// Scenario S16 (spec "Load-failure panel"): a <c>Player.log</c> that records a failed mod (with the game's Windows
/// path and a different case of the folder) turns into a warning on that mod; Check Player.log lists it with the log's
/// reason, and Show mod selects it in the library. QMM never changes the log. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldListTheModsThatFailed
{
    private const string BrokenFolder = "E2E Broken";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task AndShowTheMod()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod("E2E Fine", "QMM_E2E_Fine");
        game.AddMod(BrokenFolder, "QMM_E2E_Broken");
        game.WriteSettings(withSteamCmdStub: true);
        var log = "Mods list:\n"
            + "Mod QMM_E2E_Fine loaded.\n"
            + @"Failed init mod in C:\Games\Quasimorph\mods\e2e broken directory, reason: System.IO.FileNotFoundException: Could not load file or assembly 'MCM, Version=1.7.1.0'"
            + "\n  at Loader.Init()\n";
        File.WriteAllText(game.PlayerLogFile, log);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(2);
        await qmm.SelectRowAsync("Library.Mod.E2E Fine");

        await qmm.ClickAsync("Library.CheckPlayerLog");
        await qmm.WaitUntilAsync(
            async () => await qmm.ReadTextAsync("PlayerLog.Heading") == "1 mod failed to load at the last game start",
            "the Player.log check to count one failed mod");
        // Each card (PlayerLog.Failure.<folder>) is a Border, which AT-SPI shows but UI Automation doesn't; its Show mod is.
        await qmm.ClickAsync("PlayerLog.ShowMod");
        await qmm.WaitGoneAsync("PlayerLog");

        await qmm.WaitUntilAsync(
            async () => (await qmm.ReadTextAsync("Details.Folder")).Contains(BrokenFolder, StringComparison.Ordinal),
            "the details panel to show the failed mod");
        await Assert.That(await qmm.ReadTextAsync("Details.UniqueModName")).IsEqualTo("QMM_E2E_Broken");
        await Assert.That(File.ReadAllText(game.PlayerLogFile)).IsEqualTo(log).Because("QMM only reads Player.log");
    }
}