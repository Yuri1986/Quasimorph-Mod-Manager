using System.IO.Compression;
using System.Text.Json.Nodes;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Archive.WhenImportingAnArchive;

/// <summary>
/// Scenario S13, first part (spec "From archive", acceptance test 21): Add mod → From archive opens the system's file
/// dialog (the common dialog on Windows, GTK's on Linux), the zip of a mod folder is picked there, the trust notice is
/// accepted once, and the mod installs as <c>mods/NBKRedSpy_ShowHunger</c> (its sanitized UniqueModName) with source
/// <c>archive</c> and a place in the load order. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldInstallTheMod
{
    private const string UniqueModName = "NBKRedSpy_ShowHunger";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task PickedInTheFileDialog()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.WriteSettings(withSteamCmdStub: true);
        var archive = MakeArchive(game.Root);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(0);

        await qmm.ClickAsync("TopBar.AddMod");
        await qmm.ClickAsync("TopBar.AddMod.FromArchive");
        await qmm.ChooseFileAsync(archive);
        await qmm.WaitUntilAsync(async () => await qmm.ReadTextAsync("Dialog.Button1") == "Continue", "the trust notice");
        await qmm.ClickAsync("Dialog.Button1");

        var installed = Path.Combine(game.ModsFolder, UniqueModName);
        await qmm.WaitUntilAsync(
            () => Task.FromResult(File.Exists(Path.Combine(installed, "modmanifest.json"))),
            $"the mod to be installed as {installed}");
        await qmm.WaitUntilAsync(
            () => Task.FromResult(game.ReadModPrefs().Order.Contains(UniqueModName)),
            $"{UniqueModName} to be appended to Order");
        await Assert.That(game.ReadModPrefs().Disabled).Contains(UniqueModName).Because("a new mod starts inactive");
        await qmm.WaitForAsync($"Library.Mod.{UniqueModName}");
        var state = JsonNode.Parse(File.ReadAllText(Path.Combine(game.AppDataFolder, "state.json")))!.ToJsonString();
        await Assert.That(state).Contains("\"archive\"").Because("state.json records the mod's source as archive");
        await Assert.That(state).Contains("ShowHunger.zip");
    }

    // A zip of a "ShowHunger" mod folder, as a user would zip an existing one; the folder name differs from the
    // UniqueModName, so the install's folder name shows which one QMM uses.
    private static string MakeArchive(string root)
    {
        var source = Path.Combine(root, "archive source");
        var mod = Path.Combine(source, "ShowHunger");
        Directory.CreateDirectory(mod);
        File.WriteAllText(Path.Combine(mod, "modmanifest.json"), $$"""{ "UniqueModName": "{{UniqueModName}}", "Assemblies": [] }""");
        File.WriteAllText(Path.Combine(mod, "config.txt"), "hunger=1");
        var archive = Path.Combine(root, "ShowHunger.zip");
        ZipFile.CreateFromDirectory(source, archive);
        return archive;
    }
}