using System.Diagnostics;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.Packaging.WhenUpdatingTheInstalledCopy;

/// <summary>
/// Plan 130, package life cycle: the installed copy (Windows <c>Setup.exe</c>, Linux AppImage) starts with
/// <c>--update-feed</c> on a local feed holding a higher build, offers it at startup, and "Update now" downloads it and
/// restarts QMM as that version with its settings kept. Runs in <c>package-tests.yml</c> only, which checks the
/// installed version afterwards. Category E2E keeps them out of the default test runs; the nightly E2E job leaves out
/// Category Package.
/// </summary>
// Order 2: runs after WhenRefusingTheUpdate, which needs the old version still installed.
[NotInParallel(E2ETestGroup.Desktop, Order = 2)]
public class ShouldRestartAsTheNewVersion : PackageUpdateTestBase
{
    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Package")]
    [RunOn(OS.Windows)]
    public async Task AfterUpdateNow_OnWindows()
    {
        using (var qmm = new QmmSession(new E2ESettingsReader(new SystemEnvironment()).Read(), ["--update-feed", Settings.FeedFolder]))
        {
            await qmm.ClickAsync("SelfUpdate.UpdateNow", TimeSpan.FromSeconds(90));
            await Assert.That(await qmm.WaitForExitAsync(UpdateTimeout)).IsTrue().Because("QMM should exit so Velopack can apply the update");
        }

        await AssertRestartedAsync();
    }

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Package")]
    [RunOn(OS.Linux)]
    public async Task AfterUpdateNow_OnLinux()
    {
        using var desktop = await new AtSpiConnector(new SystemEnvironment()).ConnectAsync();
        using var appImage = Process.Start(new ProcessStartInfo(Settings.AppPath) { ArgumentList = { "--update-feed", Settings.FeedFolder } })!;

        await desktop.ClickAsync("SelfUpdate.UpdateNow", TimeSpan.FromSeconds(90));

        await AssertRestartedAsync();
        await Assert.That(await desktop.ReadTextAsync("Dialog.Message", TimeSpan.FromSeconds(60))).IsEqualTo($"Updated to {Settings.NewVersion}.");
    }

    private async Task AssertRestartedAsync()
    {
        await Assert.That(await WaitForRestartLogAsync(Settings.NewVersion)).IsTrue()
            .Because($"the restarted QMM should log that it was updated to {Settings.NewVersion}");
        await Assert.That(StoredLogLevel()).IsEqualTo("Debug").Because("the update must keep settings.json");
    }
}