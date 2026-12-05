using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Shell.WhenClickingExitInMoreMenu;

/// <summary>
/// Scenario S18, first part (the F23 spike, ADR 0005): the wizard's Skip closes it, More → Exit (a menu item in a
/// popup) is found by its <c>AutomationId</c>, and QMM exits. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldExitTheApp
{
    private static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(30);

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task FoundByAutomationId()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        machine.Game.WriteStartupChecksOff();
        var qmm = await machine.StartQmmAsync();

        // No folder is set yet, so the first-run wizard opens first (F08).
        await qmm.ClickAsync("Wizard.Skip", TimeSpan.FromSeconds(60));
        await qmm.WaitGoneAsync("FirstRunWizard");
        await qmm.ClickAsync("TopBar.More");
        await qmm.ClickAsync("More.Exit");

        await Assert.That(await qmm.WaitForExitAsync(ExitTimeout)).IsTrue().Because("More → Exit should close QMM");
    }
}