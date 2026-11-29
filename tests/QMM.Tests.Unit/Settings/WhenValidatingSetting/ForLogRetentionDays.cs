using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenValidatingSetting;

public class ForLogRetentionDays : ValidatorTestBase
{
    [Test]
    [Arguments(1)]
    [Arguments(365)]
    public async Task DaysFrom1To365_AreValid(int days)
    {
        var result = Validate(SettingKey.LogRetentionDays, new QmmSettings { LogRetentionDays = days });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    [Arguments(0)]
    [Arguments(366)]
    public async Task DaysOutside1To365_AreInvalid(int days)
    {
        var result = Validate(SettingKey.LogRetentionDays, new QmmSettings { LogRetentionDays = days });

        await Assert.That(result.Reason).IsEqualTo($"Log retention: {days} days is outside 1 to 365 days");
    }
}