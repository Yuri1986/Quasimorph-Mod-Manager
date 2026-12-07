using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenValidatingSetting;

public class ForSteamCmdBusyRetries : ValidatorTestBase
{
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(5)]
    public async Task RetriesFrom0To5_AreValid(int retries)
    {
        var result = Validate(SettingKey.SteamCmdBusyRetries, new QmmSettings { SteamCmdBusyRetries = retries });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    [Arguments(-1)]
    [Arguments(6)]
    public async Task RetriesOutside0To5_AreInvalid(int retries)
    {
        var result = Validate(SettingKey.SteamCmdBusyRetries, new QmmSettings { SteamCmdBusyRetries = retries });

        await Assert.That(result.Reason).IsEqualTo($"Retries when Steam is busy: {retries} is outside 0 to 5");
    }

    [Test]
    public async Task TheDefault_IsValid()
    {
        var settings = new QmmSettings { SteamCmdBusyRetries = SettingDefaultValues.SteamCmdBusyRetries };

        await Assert.That(Validate(SettingKey.SteamCmdBusyRetries, settings).IsValid).IsTrue();
    }
}