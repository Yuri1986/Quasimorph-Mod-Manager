using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenEditingInSettingsWindow;

public sealed class ForEverySetting : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task EachSettingOfTheTableHasAnEditorExceptTheToken()
    {
        var window = _fixture.CreateSettingsWindow();

        await Assert.That(window.Editors.Select(editor => editor.Key))
            .IsEquivalentTo(Enum.GetValues<SettingKey>().Where(key => key != SettingKey.GitHubToken));
        await Assert.That(window.GitHubToken.Status).IsEqualTo("Not set");
    }

    [Test]
    public async Task StartsFromTheEffectiveSettings()
    {
        var window = _fixture.CreateSettingsWindow();

        await Assert.That(Text(window, SettingKey.GameProcessNames)).IsEqualTo("Quasimorph.exe, Quasimorph");
        await Assert.That(Text(window, SettingKey.LogRetentionDays)).IsEqualTo("14");
        await Assert.That(((EnumChoiceSettingViewModel<LogLevelSetting>)window.Editors.Single(e => e.Key == SettingKey.LogLevel))
            .SelectedValue).IsEqualTo(LogLevelSetting.Information);
        await Assert.That(((ToggleSettingViewModel)window.Editors.Single(
            e => e.Key == SettingKey.CheckModUpdatesOnStartup)).IsChecked).IsTrue();
        await Assert.That(window.HasUnsavedChanges).IsFalse();
    }

    [Test]
    public async Task ValidatesAsTheUserTypes()
    {
        var window = _fixture.CreateSettingsWindow();
        var retention = (TextSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.LogRetentionDays);

        retention.Text = "400";
        var (wasValid, reason) = (retention.IsValid, retention.Reason);
        retention.Text = "30";

        await Assert.That(wasValid).IsFalse();
        await Assert.That(reason!).StartsWith("Log retention");
        await Assert.That(retention.IsValid).IsTrue();
        await Assert.That(retention.StatusSymbol).IsEqualTo("✓");
    }

    [Test]
    public async Task TextThatIsNotANumberBlocksSaving()
    {
        var window = _fixture.CreateSettingsWindow();
        var size = (TextSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.LogFileSizeLimitBytes);

        size.Text = "ten megabytes";

        await Assert.That(size.Reason).IsEqualTo("Log file size limit (kB): enter a whole number");
        await Assert.That(size.HasParseError).IsTrue();
        await Assert.That(window.SaveText).IsEqualTo("Fix the marked value");
        await Assert.That(window.SaveCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    [Arguments("-4294967295")]
    [Arguments("4294967297")]
    public async Task ANumberOutsideTheRangeOfTheSettingIsNotAWholeNumber(string text)
    {
        var window = _fixture.CreateSettingsWindow();
        var retention = (TextSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.LogRetentionDays);

        retention.Text = text;

        await Assert.That(retention.Reason).IsEqualTo("Log retention: enter a whole number");
        await Assert.That(retention.HasParseError).IsTrue();
        await Assert.That(window.SaveCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task TheModsFolderFollowsTheGameFolderBeingTyped()
    {
        var game = _fixture.CreateGameFolder(withMods: false);
        var window = _fixture.CreateSettingsWindow();
        var mods = (FolderSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.ModsFolder);

        Text(window, SettingKey.GameFolder, game);

        await Assert.That(mods.Reason).IsEqualTo($"Mods folder: {Path.Combine(game, "mods")} doesn't exist");
        await Assert.That(mods.CanCreateFolder).IsTrue();
    }

    private static string Text(SettingsWindowViewModel window, SettingKey key) =>
        ((TextSettingViewModel)window.Editors.Single(e => e.Key == key)).Text;

    private static void Text(SettingsWindowViewModel window, SettingKey key, string text) =>
        ((TextSettingViewModel)window.Editors.Single(e => e.Key == key)).Text = text;
}