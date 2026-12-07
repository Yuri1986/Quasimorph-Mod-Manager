using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenLayeringSettings;

public class ForBusyRetries : SettingsTestBase
{
    [Test]
    public async Task AnOlderFileWithoutTheValue_LoadsWithOneRetry()
    {
        WriteSettingsFile("""{ "schemaVersion": 1, "logRetentionDays": 30, "gameFolder": "game" }""");
        using var services = BuildServices();

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        await Assert.That(settings.SteamCmdBusyRetries).IsEqualTo(1);
        await Assert.That(settings.LogRetentionDays).IsEqualTo(30);
    }

    [Test]
    public async Task TheFileOverridesTheDefault()
    {
        WriteSettingsFile("""{ "schemaVersion": 1, "steamCmdBusyRetries": 0 }""");
        using var services = BuildServices();

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        await Assert.That(settings.SteamCmdBusyRetries).IsEqualTo(0);
    }
}