using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Integration.Settings.WhenSavingSettingsOnDisk;

public class ShouldSurviveRestart : OnDiskSettingsTestBase
{
    [Test]
    public async Task InANewContainer()
    {
        using (var first = BuildServices())
        {
            await first.GetRequiredService<ISettingsStore>()
                .UpdateAsync(file => file with { LogRetentionDays = 30, GameProcessNames = ["Custom"] });
        }

        using var second = BuildServices();
        var settings = second.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        await Assert.That(settings.LogRetentionDays).IsEqualTo(30);
        await Assert.That(settings.GameProcessNames).IsEquivalentTo(["Custom"]);
        await Assert.That(second.GetRequiredService<ISettingsFileReader>().LastResult!.Status)
            .IsEqualTo(SettingsFileStatus.Loaded);
    }
}