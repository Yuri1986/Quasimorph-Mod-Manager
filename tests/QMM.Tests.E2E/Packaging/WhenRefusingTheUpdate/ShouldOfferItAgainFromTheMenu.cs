using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Packaging.WhenRefusingTheUpdate;

/// <summary>
/// Scenario S20 (spec "Self-update", acceptance test 20): the installed copy started with <c>--update-feed</c> offers
/// the higher build at startup; "Later" closes the prompt, startup goes on to the mod update check, and
/// More → Check for QMM updates offers the same version again. Nothing is installed, so it runs before
/// <c>WhenUpdatingTheInstalledCopy</c> (Order 1) in <c>packages.yml</c>.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop, Order = 1)]
public class ShouldOfferItAgainFromTheMenu : PackageUpdateTestBase
{
    private const string ModCheckLine = "mods for updates";
    private static readonly TimeSpan PromptTimeout = TimeSpan.FromSeconds(90);

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Package")]
    public async Task AfterLater()
    {
        TurnOnModUpdateCheck();
        using var qmm = await StartInstalledCopyAsync();

        await qmm.WaitForAsync("SelfUpdate.UpdateNow", PromptTimeout);
        await Assert.That(await qmm.ReadTextAsync("SelfUpdate.Heading")).Contains(Settings.NewVersion);
        await Assert.That(LogContains(ModCheckLine)).IsFalse().Because("the mod update check waits for the QMM update prompt");
        await qmm.ClickAsync("SelfUpdate.Later");
        await qmm.WaitUntilAsync(() => Task.FromResult(LogContains(ModCheckLine)), "startup to go on to the mod update check", PromptTimeout);

        await qmm.ClickAsync("TopBar.More");
        await qmm.ClickAsync("More.CheckForQmmUpdates");
        await qmm.WaitForAsync("SelfUpdate.UpdateNow", PromptTimeout);
        await Assert.That(await qmm.ReadTextAsync("SelfUpdate.Heading")).Contains(Settings.NewVersion);
        await qmm.ClickAsync("SelfUpdate.Later");
    }
}