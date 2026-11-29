using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Integration.Settings.WhenSavingSettingsOnDisk;

public class ShouldReloadOptionsMonitor : OnDiskSettingsTestBase
{
    [Test]
    public async Task WithTheSavedValues()
    {
        using var services = BuildServices();
        var monitor = services.GetRequiredService<IOptionsMonitor<QmmSettings>>();
        await Assert.That(monitor.CurrentValue.GameFolder).IsNull();
        QmmSettings? notified = null;
        using var subscription = monitor.OnChange(settings => notified = settings);

        await services.GetRequiredService<ISettingsStore>()
            .UpdateAsync(file => file with { GameFolder = TempRoot, LogLevel = LogLevelSetting.Warning });

        await Assert.That(File.Exists(SettingsFile)).IsTrue();
        await Assert.That(monitor.CurrentValue.GameFolder).IsEqualTo(TempRoot);
        await Assert.That(monitor.CurrentValue.LogLevel).IsEqualTo(LogLevelSetting.Warning);
        await Assert.That(notified?.GameFolder).IsEqualTo(TempRoot);
    }
}