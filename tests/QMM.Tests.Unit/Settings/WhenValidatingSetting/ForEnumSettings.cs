using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenValidatingSetting;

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

    [Test]
    public async Task KnownModFolderNaming_IsValid()
    {
        var result = Validate(SettingKey.ModFolderNaming, new QmmSettings { ModFolderNaming = ModFolderNaming.IdOnly });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    public async Task UnknownModFolderNaming_IsInvalid()
    {
        var result = Validate(SettingKey.ModFolderNaming, new QmmSettings { ModFolderNaming = (ModFolderNaming)5 });

        await Assert.That(result.Reason).IsEqualTo("Mod folder naming: 5 isn't IdAndTitle or IdOnly");
    }
}