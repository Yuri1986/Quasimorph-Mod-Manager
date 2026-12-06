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

    [Test]
    public async Task PaneLayout_IsKeptAndDoesNotDisturbTheSettings()
    {
        using (var first = BuildServices())
        {
            await first.GetRequiredService<ISettingsStore>().UpdateAsync(file => file with
            {
                LogRetentionDays = 30,
                PaneLayout = new PaneLayout { DetailsShare = 0.35, InactiveShare = 0.4 },
            });
        }

        using var second = BuildServices();
        var file = await second.GetRequiredService<ISettingsStore>().LoadAsync();
        var settings = second.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        await Assert.That(file.PaneLayout).IsEqualTo(new PaneLayout { DetailsShare = 0.35, InactiveShare = 0.4 });
        await Assert.That(settings.LogRetentionDays).IsEqualTo(30);
        await Assert.That(second.GetRequiredService<ISettingsFileReader>().LastResult!.Status)
            .IsEqualTo(SettingsFileStatus.Loaded);
    }
}