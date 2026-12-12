using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenValidatingSetting;

/// <summary>
/// One enum setting through the generic validator; that every enum setting is registered with its own values is
/// <c>WhenValidatingSettings.ForValidationService.RegisteredEnumValidators_NameEveryAllowedValue</c>.
/// </summary>
public class ForEnumSettings : ValidatorTestBase
{
    [Test]
    [Arguments(LogLevelSetting.Debug)]
    [Arguments(LogLevelSetting.Error)]
    public async Task KnownLogLevel_IsValid(LogLevelSetting level)
    {
        var result = Validate(SettingKey.LogLevel, new QmmSettings { LogLevel = level });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    public async Task UnknownLogLevel_IsInvalid()
    {
        var result = Validate(SettingKey.LogLevel, new QmmSettings { LogLevel = (LogLevelSetting)7 });

        await Assert.That(result.Reason).IsEqualTo("Log level: 7 isn't Debug, Information, Warning or Error");
    }
}