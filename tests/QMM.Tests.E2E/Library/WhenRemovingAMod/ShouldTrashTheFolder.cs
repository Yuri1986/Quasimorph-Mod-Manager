using OpenQA.Selenium;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.Library.WhenRemovingAMod;

/// <summary>
/// Flow 5 (spec "Remove", acceptance test 10): selecting a library row and pressing Delete asks for confirmation;
/// Remove sends the folder to the trash (or QMM's fallback folder) and takes the mod out of <c>modprefs.json</c>.
/// No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldTrashTheFolder
{
    private const string Folder = "E2E Remove Me";
    private const string UniqueModName = "QMM_E2E_RemoveMe";

    // Past the 32-pixel thumbnail column, inside the title: selects the row without touching its check box.
    private const int TitleOffset = 60;

    [Test]
    [Explicit]
    [Category("E2E")]
    [RunOn(OS.Windows)]
    public async Task AndTakesItOutOfTheLoadOrder()
    {
        using var game = new FakeGameInstall();
        game.AddMod("E2E Keep", "QMM_E2E_Keep");
        var folder = game.AddMod(Folder, UniqueModName);
        game.WriteSettings(withSteamCmdStub: true);
        using var qmm = new QmmSession(new E2ESettingsReader(new SystemEnvironment()).Read(), game.AppDataFolder);

        await qmm.ClickNearLeftEdgeAsync($"Library.Mod.{Folder}", TitleOffset);
        qmm.PressKeys(Keys.Delete);
        var confirm = await qmm.FindAsync("Dialog.Button1");
        await Assert.That(confirm.Text).IsEqualTo("Remove");
        confirm.Click();

        await qmm.WaitUntilAsync(() => !Directory.Exists(folder), "the mod folder to be removed");
        await qmm.WaitUntilAsync(
            () => !game.ReadModPrefs().Order.Contains(UniqueModName),
            $"{UniqueModName} to leave modprefs.json's Order");

        // Where the system trash fails, QMM moves the folder to its own fallback and says so in a message.
        if (qmm.OpenDialogMessage() is not null)
        {
            await qmm.ClickAsync("Dialog.Button1");
        }

        await qmm.WaitUntilAsync(() => qmm.TryFind($"Library.Mod.{Folder}") is null, "the row to leave the library");
        await Assert.That(game.ReadModPrefs().Order).IsEquivalentTo(["QMM_E2E_Keep"]);
        await Assert.That(Directory.Exists(Path.Combine(game.ModsFolder, "E2E Keep"))).IsTrue();
    }
}