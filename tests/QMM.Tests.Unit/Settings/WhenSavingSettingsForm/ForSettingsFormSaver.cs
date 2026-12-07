using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.App.Settings.Models;
using QMM.App.Settings.Services;
using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Dialogs.Services;

namespace QMM.Tests.Unit.Settings.WhenSavingSettingsForm;

public class ForSettingsFormSaver
{
    private readonly ISettingsStore _store = Substitute.For<ISettingsStore>();
    private readonly RecordingDialogService _dialogs = new();
    private readonly FakeLogger<SettingsFormSaver> _logger = new();
    private readonly SettingsFormSaver _saver;

    public ForSettingsFormSaver()
    {
        _saver = new SettingsFormSaver(_store, _dialogs, _logger);
    }

    [Test]
    public async Task NothingChanged_WritesNothing()
    {
        var saved = await _saver.SaveAsync([]);

        await Assert.That(saved).IsTrue();
        await _store.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Test]
    public async Task TheChangedValues_AreWrittenAndLogged()
    {
        Func<SettingsFile, SettingsFile>? change = null;
        _store.UpdateAsync(Arg.Do<Func<SettingsFile, SettingsFile>>(c => change = c), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var saved = await _saver.SaveAsync([LaunchCommand("game --fast"), WorkshopStartPage("https://example.invalid/")]);

        await Assert.That(saved).IsTrue();
        var written = change!(new SettingsFile());
        await Assert.That(written.LaunchCommand).IsEqualTo("game --fast");
        await Assert.That(written.WorkshopStartPage).IsEqualTo("https://example.invalid/");
        await Assert.That(_logger.LatestRecord.Message).IsEqualTo("Saved settings: LaunchCommand, WorkshopStartPage");
    }

    [Test]
    public async Task AFailedWrite_IsShownAndLoggedOnce()
    {
        _store.UpdateAsync(default!, default).ThrowsAsyncForAnyArgs(new IOException("Disk full."));

        var saved = await _saver.SaveAsync([LaunchCommand("game")]);

        await Assert.That(saved).IsFalse();
        await Assert.That(_dialogs.Shown).HasSingleItem();
        await Assert.That(_dialogs.Shown[0].Title).IsEqualTo("Can't save the settings");
        await Assert.That(_dialogs.Shown[0].Message).IsEqualTo("Disk full.");
        var errors = _logger.Collector.GetSnapshot().Where(record => record.Level == LogLevel.Error).ToList();
        await Assert.That(errors).HasSingleItem();
    }

    private static TextSettingViewModel LaunchCommand(string text) =>
        Text(SettingKey.LaunchCommand, text, (f, value) => f with { LaunchCommand = value });

    private static TextSettingViewModel WorkshopStartPage(string text) =>
        Text(SettingKey.WorkshopStartPage, text, (f, value) => f with { WorkshopStartPage = value });

    private static TextSettingViewModel Text(SettingKey key, string text, Func<SettingsFile, string, SettingsFile> write)
    {
        var editor = new TextSettingViewModel(key, key.ToString(), new TextSettingAccessor(_ => string.Empty, (_, _) => null, write));
        editor.Load(new QmmSettings());
        editor.Text = text;
        return editor;
    }
}