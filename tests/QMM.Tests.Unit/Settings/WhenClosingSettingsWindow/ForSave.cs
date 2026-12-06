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
        var channel = (ChoiceSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.QmmUpdateChannel);
        channel.SelectedOption = channel.Options.Single(o => o.Value == nameof(QmmUpdateChannel.Developer));
        var naming = (ChoiceSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.ModFolderNaming);
        naming.SelectedOption = naming.Options.Single(o => o.Value == nameof(ModFolderNaming.IdOnly));

        await ((IAsyncRelayCommand)window.SaveCommand).ExecuteAsync(null);

        var json = _fixture.ReadSettingsFile()!;
        await Assert.That(window.Result).IsEqualTo(SettingsWindowResult.Saved);
        await Assert.That(json).Contains("\"logRetentionDays\": 30");
        await Assert.That(json).Contains("\"qmmUpdateChannel\": \"Developer\"");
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
    public async Task TheSaveButtonCountsTheChanges()
    {
        var window = _fixture.CreateSettingsWindow();
        await Assert.That(window.SaveText).IsEqualTo("Save");
        await Assert.That(window.FootNote).IsEqualTo("Only values you change are written to settings.json.");

        ((TextSettingViewModel)window.Editors.Single(editor => editor.Key == SettingKey.LogRetentionDays)).Text = "30";

        await Assert.That(window.ChangeCount).IsEqualTo(1);
        await Assert.That(window.SaveText).IsEqualTo("Save (1)");
        await Assert.That(window.FootNote).IsEqualTo("1 change not saved yet");
    }

    [Test]
    public async Task AValueThatCantBeReadBlocksSave()
    {
        var window = _fixture.CreateSettingsWindow();

        ((TextSettingViewModel)window.Editors.Single(editor => editor.Key == SettingKey.LogRetentionDays)).Text = "many";

        await Assert.That(window.SaveText).IsEqualTo("Fix the marked value");
        await Assert.That(window.SaveCommand.CanExecute(null)).IsFalse();
    }
}