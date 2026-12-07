using Microsoft.Extensions.Logging;

using QMM.Core.Installation.Models;

namespace QMM.Tests.Unit.Installation.WhenInstallingMod;

/// <summary>
/// An install that succeeds with warnings logs each problem once: a failure where it is caught, with its exception,
/// and a warning that has no exception as a warning.
/// </summary>
public class ForWarnings : InstallTestBase
{
    [Test]
    public async Task AnUnreadableLoadOrder_IsLoggedOnce_AsAnError()
    {
        Pipeline.WriteModPrefs("not json");

        var result = await Pipeline.Installer.InstallAsync(
            Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966));

        await Assert.That(result.Status).IsEqualTo(ModInstallStatus.Installed);
        await Assert.That(result.Warnings).Count().IsEqualTo(1);
        var problems = InstallerLog.Collector.GetSnapshot().Where(record => record.Level >= LogLevel.Warning).ToList();
        await Assert.That(problems).Count().IsEqualTo(1);
        await Assert.That(problems[0].Level).IsEqualTo(LogLevel.Error);
        await Assert.That(problems[0].Exception).IsNotNull();
    }

    [Test]
    public async Task AMissingDependency_IsLoggedOnce_AsAWarning()
    {
        var result = await Pipeline.Installer.InstallAsync(
            Pipeline.Stage("Needy", "Needy", "Needy Mod", null, null, "NotInstalled"));

        await Assert.That(result.MissingDependencies).IsEquivalentTo(["NotInstalled"]);
        var problems = InstallerLog.Collector.GetSnapshot().Where(record => record.Level >= LogLevel.Warning).ToList();
        await Assert.That(problems).Count().IsEqualTo(1);
        await Assert.That(problems[0].Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(problems[0].Message).Contains("NotInstalled");
    }

    [Test]
    public async Task NoGameDataFolder_IsLoggedOnce_AsAWarning()
    {
        Pipeline.Settings.CurrentValue.GameDataFolder = null;

        var result = await Pipeline.Installer.InstallAsync(
            Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966));

        await Assert.That(result.AddedToLoadOrder).IsFalse();
        var problems = InstallerLog.Collector.GetSnapshot().Where(record => record.Level >= LogLevel.Warning).ToList();
        await Assert.That(problems).Count().IsEqualTo(1);
        await Assert.That(problems[0].Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(problems[0].Message).Contains("Game data folder");
    }
}