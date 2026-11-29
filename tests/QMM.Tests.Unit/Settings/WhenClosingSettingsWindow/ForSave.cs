using CommunityToolkit.Mvvm.Input;

using QMM.App.Settings.Models;
using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenClosingSettingsWindow;

public sealed class ForSave : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task WritesOnlyTheChangedSettings()
    {
        var window = _fixture.CreateSettingsWindow();
        ((TextSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.LogRetentionDays)).Text = "30";
        ((ToggleSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.IncludeQmmPreReleases)).IsChecked = true;
        var naming = (ChoiceSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.ModFolderNaming);
        naming.SelectedOption = naming.Options.Single(o => o.Value == nameof(ModFolderNaming.IdOnly));

        await ((IAsyncRelayCommand)window.SaveCommand).ExecuteAsync(null);

        var json = _fixture.ReadSettingsFile()!;
        await Assert.That(window.Result).IsEqualTo(SettingsWindowResult.Saved);
        await Assert.That(json).Contains("\"logRetentionDays\": 30");
        await Assert.That(json).Contains("\"includeQmmPreReleases\": true");
        await Assert.That(json).Contains("\"modFolderNaming\": \"IdOnly\"");
        await Assert.That(json).DoesNotContain("logLevel");
        await Assert.That(json).DoesNotContain("gameProcessNames");
    }

    [Test]
    public async Task ClearingABoxRemovesTheKeySoTheDefaultApplies()
    {
        _fixture.WriteSettingsFile("""{ "schemaVersion": 1, "launchCommand": "wine Quasimorph.exe" }""");
        var window = _fixture.CreateSettingsWindow();
        ((TextSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.LaunchCommand)).Text = "  ";

        await ((IAsyncRelayCommand)window.SaveCommand).ExecuteAsync(null);

        await Assert.That(_fixture.ReadSettingsFile()!).DoesNotContain("launchCommand");
    }

    [Test]
    public async Task CancelWritesNothing()
    {
        var window = _fixture.CreateSettingsWindow();
        ((TextSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.LogRetentionDays)).Text = "30";

        window.CancelCommand.Execute(null);

        await Assert.That(window.Result).IsEqualTo(SettingsWindowResult.Closed);
        await Assert.That(_fixture.ReadSettingsFile()).IsNull();
    }

    [Test]
    public async Task RunFirstRunWizardSavesFirst()
    {
        var window = _fixture.CreateSettingsWindow();
        ((TextSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.LogRetentionDays)).Text = "30";

        await ((IAsyncRelayCommand)window.RunFirstRunWizardCommand).ExecuteAsync(null);

        await Assert.That(window.Result).IsEqualTo(SettingsWindowResult.RunWizard);
        await Assert.That(_fixture.ReadSettingsFile()!).Contains("\"logRetentionDays\": 30");
    }

    [Test]
    public async Task TheGameButtonsRunTheGameActions()
    {
        var window = _fixture.CreateSettingsWindow();

        window.LaunchGameCommand.Execute(null);
        window.OpenModsFolderCommand.Execute(null);
        window.OpenGameDataFolderCommand.Execute(null);

        await Assert.That(_fixture.Game.Calls)
            .IsEquivalentTo(["LaunchGameAsync", "OpenModsFolderAsync", "OpenGameDataFolderAsync"]);
    }
}