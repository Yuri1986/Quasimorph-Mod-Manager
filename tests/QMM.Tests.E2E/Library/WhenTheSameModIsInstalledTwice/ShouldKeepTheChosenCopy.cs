using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Library.WhenTheSameModIsInstalledTwice;

/// <summary>
/// Scenario S07, offline part (spec "Library": duplicate UniqueModName and Keep this copy, acceptance test 6): a
/// manual <c>MCM</c> folder and an untracked <c>3469678797</c> folder hold the same UniqueModName. The details panel
/// warns about both folders, and Keep this copy on <c>MCM</c> sends the other copy to the trash through Remove, while
/// the mod stays in the load order. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldKeepTheChosenCopy
{
    private const string Manual = "MCM";
    private const string IdFolder = "3469678797";
    private const string UniqueModName = "Crynano_ModConfigMenu";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task AndTrashTheOtherCopy()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.AddMod(Manual, UniqueModName);
        var other = game.AddCopy(IdFolder, UniqueModName);
        game.WriteSettings(withSteamCmdStub: true);
        var qmm = await machine.StartQmmAsync();
        await qmm.WaitForAsync($"Library.Mod.{IdFolder}", TimeSpan.FromSeconds(60));

        await qmm.SelectRowAsync($"Library.Mod.{Manual}");
        var warning = string.Empty;
        await qmm.WaitUntilAsync(
            async () => (warning = await qmm.ReadTextAsync("Details.Warning.Text")).Contains("installed more than once", StringComparison.Ordinal),
            $"the details panel to warn about the duplicate (it says \"{warning}\")");
        await Assert.That(warning).Contains($"\"{Manual}\"").And.Contains($"\"{IdFolder}\"");

        await qmm.ClickAsync("Details.KeepThisCopy");
        await qmm.WaitUntilAsync(
            async () => await qmm.ReadTextAsync("Dialog.Button1") == "Remove",
            "Keep this copy to ask before removing the other copy");
        await qmm.ClickAsync("Dialog.Button1");

        await qmm.WaitUntilAsync(() => Task.FromResult(!Directory.Exists(other)), "the other copy to be removed");
        await qmm.WaitGoneAsync($"Library.Mod.{IdFolder}");
        await Assert.That(machine.TrashHolds(other)).IsTrue().Because("Keep this copy removes through Remove, into the trash");
        await Assert.That(Directory.Exists(Path.Combine(game.ModsFolder, Manual))).IsTrue();
        await Assert.That(game.ReadModPrefs().Order).Contains(UniqueModName).Because("the kept copy still loads");
    }
}