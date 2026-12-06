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

    [Test]
    [Arguments(ThemeSetting.System)]
    [Arguments(ThemeSetting.Light)]
    public async Task KnownTheme_IsValid(ThemeSetting theme)
    {
        var result = Validate(SettingKey.Theme, new QmmSettings { Theme = theme });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    public async Task UnknownTheme_IsInvalid()
    {
        var result = Validate(SettingKey.Theme, new QmmSettings { Theme = (ThemeSetting)9 });

        await Assert.That(result.Reason).IsEqualTo("Theme: 9 isn't System, Dark or Light");
    }

    [Test]
    [Arguments(AccentSetting.Orange)]
    [Arguments(AccentSetting.Purple)]
    public async Task KnownAccent_IsValid(AccentSetting accent)
    {
        var result = Validate(SettingKey.Accent, new QmmSettings { Accent = accent });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    public async Task UnknownAccent_IsInvalid()
    {
        var result = Validate(SettingKey.Accent, new QmmSettings { Accent = (AccentSetting)9 });

        await Assert.That(result.Reason).IsEqualTo("Accent colour: 9 isn't Orange, Red, Green, Teal, Blue or Purple");
    }

    [Test]
    [Arguments(QmmUpdateChannel.Stable)]
    [Arguments(QmmUpdateChannel.Developer)]
    public async Task KnownQmmUpdateChannel_IsValid(QmmUpdateChannel channel)
    {
        var result = Validate(SettingKey.QmmUpdateChannel, new QmmSettings { QmmUpdateChannel = channel });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    public async Task UnknownQmmUpdateChannel_IsInvalid()
    {
        var result = Validate(SettingKey.QmmUpdateChannel, new QmmSettings { QmmUpdateChannel = (QmmUpdateChannel)4 });

        await Assert.That(result.Reason).IsEqualTo("QMM update channel: 4 isn't Stable, ReleaseCandidate or Developer");
    }
}