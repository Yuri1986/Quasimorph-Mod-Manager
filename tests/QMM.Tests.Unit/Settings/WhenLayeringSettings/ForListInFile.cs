using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenLayeringSettings;

public class ForListInFile : SettingsTestBase
{
    [Test]
    public async Task ShorterList_ReplacesTheDefaultList()
    {
        WriteSettingsFile("""{ "schemaVersion": 1, "gameProcessNames": ["Custom"] }""");
        using var services = BuildServices();

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        await Assert.That(settings.GameProcessNames).IsEquivalentTo(["Custom"]);
    }

    [Test]
    public async Task EmptyList_StaysEmpty()
    {
        WriteSettingsFile("""{ "schemaVersion": 1, "gameProcessNames": [] }""");
        using var services = BuildServices();

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        await Assert.That(settings.GameProcessNames).IsEmpty();
    }
}