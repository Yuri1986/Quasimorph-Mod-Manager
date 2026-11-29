using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using NSubstitute;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenValidatingSettings;

public class ForValidationService : SettingsTestBase
{
    [Test]
    public async Task NoKeys_ValidatesEverySetting()
    {
        using var services = BuildServices();

        var results = services.GetRequiredService<ISettingsValidationService>().Validate();

        await Assert.That(results.Select(result => result.Key)).IsEquivalentTo(Enum.GetValues<SettingKey>());
    }

    [Test]
    public async Task GivenKeys_AreValidatedOnceInOrder()
    {
        using var services = BuildServices();

        var results = services.GetRequiredService<ISettingsValidationService>()
            .Validate(SettingKey.LogLevel, SettingKey.GameFolder, SettingKey.LogLevel);

        await Assert.That(results.Select(result => result.Key)).IsEquivalentTo([SettingKey.LogLevel, SettingKey.GameFolder]);
        await Assert.That(results[0].IsValid).IsTrue();
        await Assert.That(results[1].Reason).IsEqualTo("Game folder: not set");
    }

    [Test]
    public async Task CurrentSettingsAreUsed()
    {
        WriteSettingsFile("""{ "schemaVersion": 1, "logRetentionDays": 0 }""");
        using var services = BuildServices();

        var result = services.GetRequiredService<ISettingsValidationService>().Validate(SettingKey.LogRetentionDays)[0];

        await Assert.That(result.IsValid).IsFalse();
    }

    [Test]
    public async Task UnsavedSettingsCanBeValidated()
    {
        using var services = BuildServices();

        var result = services.GetRequiredService<ISettingsValidationService>()
            .Validate(new QmmSettings { LogRetentionDays = 400 }, SettingKey.LogRetentionDays)[0];

        await Assert.That(result.IsValid).IsFalse();
    }

    [Test]
    public async Task EverySettingHasADisplayName()
    {
        using var services = BuildServices();
        var validation = services.GetRequiredService<ISettingsValidationService>();

        var names = Enum.GetValues<SettingKey>().Select(validation.GetDisplayName).ToList();

        await Assert.That(names.All(name => !string.IsNullOrWhiteSpace(name))).IsTrue();
        await Assert.That(names.Distinct().Count()).IsEqualTo(names.Count);
        await Assert.That(validation.GetDisplayName(SettingKey.GameDataFolder)).IsEqualTo("Game data folder");
    }

    [Test]
    public async Task MissingValidator_IsRefused()
    {
        var monitor = Substitute.For<IOptionsMonitor<QmmSettings>>();

        await Assert.That(() => new SettingsValidationService([new LogLevelValidator()], monitor))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task DuplicateValidator_IsRefused()
    {
        var monitor = Substitute.For<IOptionsMonitor<QmmSettings>>();
        ISettingValidator[] validators =
        [
            .. Enum.GetValues<SettingKey>().Select(key => new NoRuleSettingValidator(key, key.ToString())),
            new LogLevelValidator(),
        ];

        await Assert.That(() => new SettingsValidationService(validators, monitor)).Throws<ArgumentException>();
    }
}