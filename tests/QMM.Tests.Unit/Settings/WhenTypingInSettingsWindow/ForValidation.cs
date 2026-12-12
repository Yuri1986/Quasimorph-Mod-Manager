using CommunityToolkit.Mvvm.Input;

using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenTypingInSettingsWindow;

// The validators touch the file system, so typing validates once it pauses; everything that reads the result
// validates first.
public sealed class ForValidation : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public ForValidation()
    {
        _fixture.Debouncer.RunsAtOnce = false;
    }

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task ItValidatesOnlyOnceTypingPauses()
    {
        var window = _fixture.CreateSettingsWindow();
        var retention = TextEditor(window, SettingKey.LogRetentionDays);

        retention.Text = "400";
        var validWhileTyping = retention.IsValid;
        _fixture.Debouncer.Elapse();

        await Assert.That(validWhileTyping).IsTrue();
        await Assert.That(_fixture.Debouncer.LastDelay).IsEqualTo(TimeSpan.FromMilliseconds(250));
        await Assert.That(retention.IsValid).IsFalse();
        await Assert.That(retention.Reason!).StartsWith("Log retention");
    }

    [Test]
    public async Task TheMarksEndUpAsIfEveryKeystrokeWasValidated()
    {
        using var immediate = new SettingsFormFixture();
        immediate.Debouncer.RunsAtOnce = true;
        var debounced = _fixture.CreateSettingsWindow();
        var validatedAtOnce = immediate.CreateSettingsWindow();

        foreach (var window in new[] { debounced, validatedAtOnce })
        {
            foreach (var text in new[] { "4", "40", "400" })
            {
                TextEditor(window, SettingKey.LogRetentionDays).Text = text;
            }

            TextEditor(window, SettingKey.LogFileSizeLimitBytes).Text = "ten megabytes";
            TextEditor(window, SettingKey.GameFolder).Text = "relative/game";
        }

        _fixture.Debouncer.Elapse();

        await Assert.That(Marks(debounced)).IsEquivalentTo(Marks(validatedAtOnce));
        await Assert.That(debounced.SaveText).IsEqualTo(validatedAtOnce.SaveText);
    }

    [Test]
    public async Task LeavingTheBoxValidatesAtOnce()
    {
        var window = _fixture.CreateSettingsWindow();
        var retention = TextEditor(window, SettingKey.LogRetentionDays);

        retention.Text = "400";
        retention.CommitEdit();

        await Assert.That(retention.IsValid).IsFalse();
        await Assert.That(_fixture.Debouncer.IsPending).IsFalse();
    }

    [Test]
    public async Task TheChangeCountFollowsTheTypingAtOnce()
    {
        var window = _fixture.CreateSettingsWindow();

        TextEditor(window, SettingKey.LogRetentionDays).Text = "30";

        await Assert.That(window.ChangeCount).IsEqualTo(1);
        await Assert.That(window.SaveText).IsEqualTo("Save (1)");
        await Assert.That(_fixture.Debouncer.IsPending).IsTrue();
    }

    [Test]
    public async Task SaveValidatesFirst_AndKeepsTheWindowOpenForTextThatIsNotANumber()
    {
        var window = _fixture.CreateSettingsWindow();
        var closed = false;
        window.CloseRequested += (_, _) => closed = true;
        var size = TextEditor(window, SettingKey.LogFileSizeLimitBytes);

        size.Text = "ten megabytes";
        var enabledWhileTyping = window.SaveCommand.CanExecute(null);
        await ((IAsyncRelayCommand)window.SaveCommand).ExecuteAsync(null);

        await Assert.That(enabledWhileTyping).IsTrue();
        await Assert.That(closed).IsFalse();
        await Assert.That(size.HasParseError).IsTrue();
        await Assert.That(window.SaveCommand.CanExecute(null)).IsFalse();
        await Assert.That(_fixture.ReadSettingsFile()).IsNull();
    }

    [Test]
    public async Task SaveValidatesFirst_AndSavesTheTypedValue()
    {
        var window = _fixture.CreateSettingsWindow();
        var closed = false;
        window.CloseRequested += (_, _) => closed = true;

        TextEditor(window, SettingKey.LogRetentionDays).Text = "30";
        await ((IAsyncRelayCommand)window.SaveCommand).ExecuteAsync(null);

        await Assert.That(closed).IsTrue();
        await Assert.That(_fixture.ReadSettingsFile()!).Contains("\"logRetentionDays\": 30");
    }

    [Test]
    public async Task CreateFolderValidatesFirst_AndDoesNothingWhenTheFolderIsNoLongerOffered()
    {
        var game = _fixture.CreateGameFolder(withMods: false);
        var window = _fixture.CreateSettingsWindow();
        var mods = (FolderSettingViewModel)window.Editors.Single(editor => editor.Key == SettingKey.ModsFolder);
        TextEditor(window, SettingKey.GameFolder).Text = game;
        _fixture.Debouncer.Elapse();
        var offeredBefore = mods.CanCreateFolder;

        mods.Text = "relative/mods";
        mods.CreateFolderCommand.Execute(null);

        await Assert.That(offeredBefore).IsTrue();
        await Assert.That(mods.CanCreateFolder).IsFalse();
        await Assert.That(mods.IsValid).IsFalse();
        await Assert.That(_fixture.Dialogs.Shown).IsEmpty();
        await Assert.That(_fixture.FileSystem.Directory.Exists(Path.Combine(game, "mods"))).IsFalse();
    }

    [Test]
    public async Task ClosingTheWindowDropsAWaitingValidation()
    {
        var window = _fixture.CreateSettingsWindow();
        var retention = TextEditor(window, SettingKey.LogRetentionDays);

        retention.Text = "400";
        await window.OnWindowClosedAsync();

        await Assert.That(_fixture.Debouncer.IsPending).IsFalse();
        await Assert.That(retention.IsValid).IsTrue();
    }

    [Test]
    public async Task AChoiceValidatesAtOnce()
    {
        var window = _fixture.CreateSettingsWindow();
        var level = (EnumChoiceSettingViewModel<LogLevelSetting>)window.Editors.Single(editor => editor.Key == SettingKey.LogLevel);

        level.SelectedOption = level.Choices.Single(option => option.Value == LogLevelSetting.Debug);

        await Assert.That(_fixture.Debouncer.IsPending).IsFalse();
        await Assert.That(window.ChangeCount).IsEqualTo(1);
    }

    private static TextSettingViewModel TextEditor(SettingsWindowViewModel window, SettingKey key) =>
        (TextSettingViewModel)window.Editors.Single(editor => editor.Key == key);

    private static List<string> Marks(SettingsWindowViewModel window) =>
        [.. window.Editors.Select(editor => $"{editor.Key} {editor.StatusSymbol} {editor.Reason}")];
}