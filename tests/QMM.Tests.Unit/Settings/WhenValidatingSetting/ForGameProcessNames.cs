using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenValidatingSetting;

public class ForGameProcessNames : ValidatorTestBase
{
    [Test]
    public async Task SomeNames_AreValid()
    {
        var result = Validate(SettingKey.GameProcessNames, new QmmSettings { GameProcessNames = ["Quasimorph"] });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    public async Task NoNames_AreInvalid()
    {
        var result = Validate(SettingKey.GameProcessNames, new QmmSettings { GameProcessNames = [] });

        await Assert.That(result.Reason).IsEqualTo("Game process names: not set");
    }

    [Test]
    public async Task AnEmptyName_IsInvalid()
    {
        var result = Validate(SettingKey.GameProcessNames, new QmmSettings { GameProcessNames = ["Quasimorph", " "] });

        await Assert.That(result.Reason).IsEqualTo("Game process names: contains an empty name");
    }
}