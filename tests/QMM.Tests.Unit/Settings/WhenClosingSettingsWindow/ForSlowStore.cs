using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.DependencyInjection;

using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenClosingSettingsWindow;

/// <summary>
/// The settings store runs the change after its own awaits, possibly on a pool thread, so the values are taken from
/// the editors when Save is pressed, not when the store gets round to the change.
/// </summary>
public sealed class ForSlowStore : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();
    private readonly DeferredSettingsStore _store = new();

    public ForSlowStore()
    {
        _fixture.ConfigureServices = services => services.AddSingleton<ISettingsStore>(_store);
    }

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task SavesTheValuesShownWhenSaveWasPressed()
    {
        var window = _fixture.CreateSettingsWindow();
        var retention = (TextSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.LogRetentionDays);
        var check = (ToggleSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.CheckModUpdatesOnStartup);
        var level = (EnumChoiceSettingViewModel<LogLevelSetting>)window.Editors.Single(e => e.Key == SettingKey.LogLevel);
        retention.Text = "30";
        check.IsChecked = false;
        level.SelectedOption = level.Choices.Single(o => o.Value == LogLevelSetting.Debug);

        var saving = ((IAsyncRelayCommand)window.SaveCommand).ExecuteAsync(null);
        var pending = _store.PendingCount;
        retention.Text = "45";
        check.IsChecked = true;
        level.SelectedOption = level.Choices.Single(o => o.Value == LogLevelSetting.Error);
        _store.RunPending();
        await saving;

        await Assert.That(pending).IsEqualTo(1);
        await Assert.That(_store.Current.LogRetentionDays).IsEqualTo(30);
        await Assert.That(_store.Current.CheckModUpdatesOnStartup).IsFalse();
        await Assert.That(_store.Current.LogLevel).IsEqualTo(LogLevelSetting.Debug);
    }
}