using System.Reflection;

using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenReadingSettingsCatalog;

public class ForEverySetting
{
    private readonly SettingsCatalog _catalog = new();
    private readonly SettingSampleValues _samples = new();

    [Test]
    public async Task EachSettingKeyHasOneEntry_InEnumOrder()
    {
        await Assert.That(_catalog.All.Select(definition => definition.Key))
            .IsEquivalentTo(Enum.GetValues<SettingKey>(), TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task DisplayNames_AreSetAndDistinct()
    {
        var names = _catalog.All.Select(definition => definition.DisplayName).ToList();

        await Assert.That(names.All(name => !string.IsNullOrWhiteSpace(name))).IsTrue();
        await Assert.That(names.Distinct().Count()).IsEqualTo(names.Count);
        await Assert.That(_catalog.Get(SettingKey.LogRetentionDays).DisplayName).IsEqualTo("Log retention");
    }

    [Test]
    public async Task OnlyTheGitHubToken_HasNoValueInQmmSettings()
    {
        await Assert.That(_catalog.All.Where(definition => definition.FormatValue is null).Select(definition => definition.Key))
            .IsEquivalentTo([SettingKey.GitHubToken]);
        await Assert.That(_catalog.All.Where(definition => definition.Storage != SettingStorage.Settings).Select(definition => definition.Key))
            .IsEquivalentTo([SettingKey.GitHubToken]);
        await Assert.That(_catalog.Get(SettingKey.GitHubToken).Storage).IsEqualTo(SettingStorage.GitHubTokenStore);
    }

    [Test]
    public async Task EachValue_IsReadFromThePropertyOfTheSameName()
    {
        var baseline = new QmmSettings();
        foreach (var definition in _catalog.All.Where(definition => definition.FormatValue is not null))
        {
            var property = typeof(QmmSettings).GetProperty(definition.Key.ToString(), BindingFlags.Public | BindingFlags.Instance);
            await Assert.That(property).IsNotNull().Because(definition.Key.ToString());

            var changed = baseline.Clone();
            property!.SetValue(changed, _samples.For(property));

            foreach (var other in _catalog.All.Where(other => other.FormatValue is not null))
            {
                var differs = other.FormatValue!(changed) != other.FormatValue(baseline);
                await Assert.That(differs).IsEqualTo(other.Key == definition.Key)
                    .Because($"{other.Key} after changing {definition.Key}");
            }
        }
    }

    [Test]
    public async Task Values_UseInvariantText()
    {
        var settings = new QmmSettings { LogFileSizeLimitBytes = 4_200_000_000L, CheckModUpdatesOnStartup = true };

        await Assert.That(_catalog.Get(SettingKey.LogFileSizeLimitBytes).FormatValue!(settings)).IsEqualTo("4200000000");
        await Assert.That(_catalog.Get(SettingKey.CheckModUpdatesOnStartup).FormatValue!(settings)).IsEqualTo("true");
    }
}