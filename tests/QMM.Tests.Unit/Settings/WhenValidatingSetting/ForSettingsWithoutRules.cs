using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenValidatingSetting;

public class ForSettingsWithoutRules : ValidatorTestBase
{
    [Test]
    [Arguments(SettingKey.LaunchCommand)]
    [Arguments(SettingKey.GitHubToken)]
    [Arguments(SettingKey.CheckQmmUpdatesOnStartup)]
    [Arguments(SettingKey.CheckModUpdatesOnStartup)]
    [Arguments(SettingKey.IncludeQmmPreReleases)]
    public async Task AnyValue_IsValid(SettingKey key)
    {
        var result = Validate(key, new QmmSettings());

        await Assert.That(result).IsEqualTo(new SettingValidationResult(key, true, null, null));
    }
}