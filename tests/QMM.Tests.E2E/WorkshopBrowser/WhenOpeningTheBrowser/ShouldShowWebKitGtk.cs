using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.WorkshopBrowser.WhenOpeningTheBrowser;

/// <summary>
/// Linux confirmation flow 6 (plan 130, spec "Workshop browser"): with WebKitGTK installed, Workshop opens the browser
/// window with its web view instead of the "engine missing" note. The page content is out of reach on Linux
/// (WebKitGTK has no debugging hook for Playwright); the Playwright WebKit tests cover the page script.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldShowWebKitGtk
{
    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("LinuxConfirmation")]
    [RunOn(OS.Linux)]
    public async Task OnLinux()
    {
        using var rig = new LinuxConfirmationRig();
        rig.WriteSettings(withSteamCmdStub: true);
        await rig.StartAsync();

        await rig.Desktop.ClickAsync("TopBar.Workshop", TimeSpan.FromSeconds(60));
        await rig.Desktop.FindAsync("WorkshopBrowser");
        await Assert.That(await rig.Desktop.TryFindAsync("WorkshopBrowser.EngineMissing")).IsNull()
            .Because("WebKitGTK is installed, so the browser should show the page, not the install note");
    }
}