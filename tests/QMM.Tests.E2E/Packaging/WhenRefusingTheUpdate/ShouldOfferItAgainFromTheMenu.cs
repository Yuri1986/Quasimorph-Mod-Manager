using System.Diagnostics;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.Packaging.WhenRefusingTheUpdate;

/// <summary>
/// Scenario S20 (spec "Self-update", acceptance test 20): the installed copy started with <c>--update-feed</c> offers
/// the higher build at startup; "Later" closes the prompt, startup goes on to the mod update check, and
/// More → Check for QMM updates offers the same version again. Nothing is installed, so it runs before
/// <c>WhenUpdatingTheInstalledCopy</c> (Order 1) in <c>package-tests.yml</c>.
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
    [RunOn(OS.Windows)]
    public async Task AfterLater_OnWindows()
    {
        TurnOnModUpdateCheck();
        using var qmm = new QmmSession(new E2ESettingsReader(new SystemEnvironment()).Read(), ["--update-feed", Settings.FeedFolder]);

        await qmm.FindAsync("SelfUpdate.UpdateNow", PromptTimeout);
        await Assert.That(qmm.TryReadText("SelfUpdate.Heading") ?? string.Empty).Contains(Settings.NewVersion);
        await Assert.That(LogContains(ModCheckLine)).IsFalse().Because("the mod update check waits for the QMM update prompt");
        await qmm.ClickAsync("SelfUpdate.Later");
        await qmm.WaitUntilAsync(() => LogContains(ModCheckLine), "startup to go on to the mod update check", PromptTimeout);

        await qmm.ClickAsync("TopBar.More");
        await qmm.ClickAsync("More.CheckForQmmUpdates");
        await qmm.FindAsync("SelfUpdate.UpdateNow", PromptTimeout);
        await Assert.That(qmm.TryReadText("SelfUpdate.Heading") ?? string.Empty).Contains(Settings.NewVersion);
        await qmm.ClickAsync("SelfUpdate.Later");
    }

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Package")]
    [RunOn(OS.Linux)]
    public async Task AfterLater_OnLinux()
    {
        TurnOnModUpdateCheck();
        using var desktop = await new AtSpiConnector(new SystemEnvironment()).ConnectAsync();
        using var appImage = Process.Start(new ProcessStartInfo(Settings.AppPath) { ArgumentList = { "--update-feed", Settings.FeedFolder } })!;

        await desktop.FindAsync("SelfUpdate.UpdateNow", PromptTimeout);
        await Assert.That(await desktop.ReadTextAsync("SelfUpdate.Heading")).Contains(Settings.NewVersion);
        await Assert.That(LogContains(ModCheckLine)).IsFalse().Because("the mod update check waits for the QMM update prompt");
        await desktop.ClickAsync("SelfUpdate.Later");
        await AtSpiDesktop.WaitUntilAsync(() => Task.FromResult(LogContains(ModCheckLine)), "startup to go on to the mod update check", PromptTimeout);

        await desktop.ClickAsync("TopBar.More");
        await desktop.ClickAsync("More.CheckForQmmUpdates");
        await desktop.FindAsync("SelfUpdate.UpdateNow", PromptTimeout);
        await Assert.That(await desktop.ReadTextAsync("SelfUpdate.Heading")).Contains(Settings.NewVersion);
        await desktop.ClickAsync("SelfUpdate.Later");
    }
}