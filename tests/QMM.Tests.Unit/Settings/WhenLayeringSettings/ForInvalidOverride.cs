using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenLayeringSettings;

public class ForInvalidOverride : SettingsTestBase
{
    [Test]
    public async Task ABadArgument_IsDropped_AndTheFileValueApplies()
    {
        WriteSettingsFile("""{ "schemaVersion": 1, "logRetentionDays": 30 }""");
        using var services = BuildServices("--LogRetentionDays=abc");

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        await Assert.That(settings.LogRetentionDays).IsEqualTo(30);
        await Assert.That(services.GetRequiredService<IRejectedSettingOverrides>().Problems)
            .IsEquivalentTo(["Ignored the argument --LogRetentionDays: \"abc\" isn't a valid value for LogRetentionDays."]);
    }

    [Test]
    public async Task ABadArgument_LetsTheEnvironmentValueApply()
    {
        Environment.WithVariable("QMM_LogRetentionDays", "21");
        using var services = BuildServices("--LogRetentionDays=abc");

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        await Assert.That(settings.LogRetentionDays).IsEqualTo(21);
    }

    [Test]
    public async Task ABadEnvironmentVariable_IsDropped_AndOtherOverridesStillApply()
    {
        Environment.WithVariable("QMM_Theme", "Purple");
        using var services = BuildServices("--LogRetentionDays=21");

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        await Assert.That(settings.Theme).IsEqualTo(ThemeSetting.System);
        await Assert.That(settings.LogRetentionDays).IsEqualTo(21);
        await Assert.That(services.GetRequiredService<IRejectedSettingOverrides>().Problems)
            .IsEquivalentTo(["Ignored the environment variable QMM_Theme: \"Purple\" isn't a valid value for Theme."]);
    }
}