using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.Shell.WhenClickingExitInMoreMenu;

/// <summary>
/// The F23 spike (ADR 0005), moved to the top bar: Appium starts the published QMM, finds More and More → Exit by
/// their <c>AutomationId</c>, clicks them, and the app exits. Runs nightly on Windows only.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldExitTheApp
{
    private static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(30);

    [Test]
    [Explicit]
    [Category("E2E")]
    [RunOn(OS.Windows)]
    public async Task FoundByAutomationId()
    {
        using var game = new FakeGameInstall();
        game.WriteStartupChecksOff();
        using var qmm = new QmmSession(new E2ESettingsReader(new SystemEnvironment()).Read(), game.AppDataFolder);

        // No folder is set yet, so the first-run wizard opens first (F08).
        await qmm.ClickAsync("Wizard.Skip");
        await qmm.ClickAsync("TopBar.More");
        await qmm.ClickAsync("More.Exit");

        await Assert.That(qmm.ProcessIds).IsNotEmpty();
        await Assert.That(await qmm.WaitForExitAsync(ExitTimeout)).IsTrue().Because("More → Exit should close QMM");
    }
}