using CommunityToolkit.Mvvm.Input;

using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenEditingInSettingsWindow;

public sealed class ForLoggingSettings : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task LogLevelOffersNamesForUsersAndStoresTheLevels()
    {
        var window = _fixture.CreateSettingsWindow();
        var level = (EnumChoiceSettingViewModel<LogLevelSetting>)window.Editors.Single(e => e.Key == SettingKey.LogLevel);

        await Assert.That(level.Choices.Select(option => (option.Value, option.Label))).IsEquivalentTo([
            (LogLevelSetting.Debug, "Full"),
            (LogLevelSetting.Information, "Basic"),
            (LogLevelSetting.Warning, "Warnings and errors"),
            (LogLevelSetting.Error, "Errors only"),
        ]);
        await Assert.That(level.SelectedOption!.Label).IsEqualTo("Basic");
    }

    [Test]
    public async Task PickingALevelSavesItsStoredName()
    {
        var window = _fixture.CreateSettingsWindow();
        var level = (ChoiceSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.LogLevel);
        level.SelectedOption = level.Options.Single(option => option.Label == "Warnings and errors");

        await ((IAsyncRelayCommand)window.SaveCommand).ExecuteAsync(null);

        await Assert.That(_fixture.ReadSettingsFile()!).Contains("\"logLevel\": \"Warning\"");
    }

    [Test]
    public async Task SizeLimitShowsItsUnitAndTheValueInKilobytes()
    {
        var window = _fixture.CreateSettingsWindow();
        var size = (TextSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.LogFileSizeLimitBytes);

        await Assert.That(size.DisplayName).IsEqualTo("Log file size limit (kB)");
        await Assert.That(size.Text).IsEqualTo("10240");
    }

    [Test]
    public async Task SizeLimitTypedInKilobytesIsSavedInBytes()
    {
        var window = _fixture.CreateSettingsWindow();
        var size = (TextSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.LogFileSizeLimitBytes);
        size.Text = "2048";

        await ((IAsyncRelayCommand)window.SaveCommand).ExecuteAsync(null);

        await Assert.That(size.IsValid).IsTrue();
        await Assert.That(_fixture.ReadSettingsFile()!).Contains("\"logFileSizeLimitBytes\": 2097152");
    }

    [Test]
    public async Task SizeLimitBelowTheMinimumIsExplainedInKilobytes()
    {
        var window = _fixture.CreateSettingsWindow();
        var size = (TextSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.LogFileSizeLimitBytes);

        size.Text = "512";

        await Assert.That(size.Reason)
            .IsEqualTo("Log file size limit (kB): 512 kB is outside 1 MB to 1 GB (1024 to 1048576 kB)");
    }
}