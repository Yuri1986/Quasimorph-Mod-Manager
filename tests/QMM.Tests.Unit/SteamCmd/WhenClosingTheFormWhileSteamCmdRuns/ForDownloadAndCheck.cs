using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Dialogs.Models;
using QMM.App.Settings.Models;
using QMM.App.Settings.Services;
using QMM.App.Settings.ViewModels;
using QMM.App.Setup.Services;
using QMM.App.Setup.ViewModels;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Setup.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenClosingTheFormWhileSteamCmdRuns;

/// <summary>
/// Spec "First-run wizard" and "Settings window": closing the window while "Download SteamCMD" or "Check SteamCMD"
/// runs cancels it (as Cancel does) and says so once; closing it while nothing runs shows nothing.
/// </summary>
public sealed class ForDownloadAndCheck : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task ARunningDownload_IsCancelled_AndTheUserIsToldOnce()
    {
        _fixture.SteamCmd.Gate = new TaskCompletionSource();
        var window = _fixture.CreateSettingsWindow();
        var folder = (FolderSettingViewModel)window.Editors.Single(editor => editor.Key == SettingKey.SteamCmdFolder);
        var textBefore = folder.Text;
        var download = window.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);
        await Assert.That(window.SteamCmdDownload.IsRunning).IsTrue();

        window.OnWindowClosed();
        await download;

        var shown = _fixture.Dialogs.Shown.Single();
        await Assert.That(shown.Kind).IsEqualTo(DialogKind.Information);
        await Assert.That(shown.Title).IsEqualTo("SteamCMD download stopped");
        await Assert.That(shown.Message)
            .IsEqualTo("The SteamCMD download was stopped because the window was closed. Start it again from Settings.");
        await Assert.That(window.SteamCmdDownload.Status).IsEqualTo("Download cancelled.");
        await Assert.That(window.SteamCmdDownload.IsRunning).IsFalse();
        await Assert.That(folder.Text).IsEqualTo(textBefore);
    }

    [Test]
    public async Task ARunningCheck_IsCancelled_AndTheUserIsToldOnce()
    {
        _fixture.SteamCmdCheck.Gate = new TaskCompletionSource();
        var wizard = _fixture.CreateWizard();
        var check = wizard.SteamCmdDownload.CheckCommand.ExecuteAsync(null);

        wizard.OnWindowClosed();
        await check;

        var shown = _fixture.Dialogs.Shown.Single();
        await Assert.That(shown.Title).IsEqualTo("SteamCMD check stopped");
        await Assert.That(shown.Message)
            .IsEqualTo("The SteamCMD check was stopped because the window was closed. Start it again from Settings.");
        await Assert.That(wizard.SteamCmdDownload.Status).IsEqualTo("Check cancelled.");
    }

    [Test]
    public async Task NothingRunning_ShowsNothing()
    {
        var window = _fixture.CreateSettingsWindow();

        window.OnWindowClosed();

        await Assert.That(_fixture.Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task AFinishedDownload_ShowsNothingWhenTheWindowCloses()
    {
        var window = _fixture.CreateSettingsWindow();
        await window.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);

        window.OnWindowClosed();

        await Assert.That(_fixture.Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task ACancelPressedByTheUser_ShowsNoMessage()
    {
        _fixture.SteamCmd.Gate = new TaskCompletionSource();
        var window = _fixture.CreateSettingsWindow();
        var download = window.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);

        window.SteamCmdDownload.CancelCommand.Execute(null);
        await download;

        await Assert.That(window.SteamCmdDownload.Status).IsEqualTo("Download cancelled.");
        await Assert.That(_fixture.Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task TheSettingsWindowOpener_StopsTheDownloadWhenTheWindowCloses()
    {
        _fixture.SteamCmd.Gate = new TaskCompletionSource();
        Task? download = null;
        _fixture.Dialogs.AnswerDialog<SettingsWindowViewModel>(window =>
        {
            download = window.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);
            return SettingsWindowResult.Closed;
        });

        await new SettingsWindowOpener(_fixture.CreateSettingsWindow, _fixture.Dialogs, new RecordingWizardOpener()).OpenAsync();
        await download!;

        await Assert.That(_fixture.Dialogs.Shown.Select(dialog => dialog.Title)).Contains("SteamCMD download stopped");
    }

    [Test]
    public async Task TheWizardOpener_StopsTheDownloadWhenTheWizardCloses()
    {
        _fixture.SteamCmd.Gate = new TaskCompletionSource();
        Task? download = null;
        _fixture.Dialogs.AnswerDialog<FirstRunWizardViewModel>(wizard =>
        {
            download = wizard.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);
            return false;
        });
        var opener = new FirstRunWizardOpener(
            () => _fixture.Services.GetRequiredService<FirstRunWizardViewModel>(),
            _fixture.Dialogs,
            _fixture.Appearance,
            NullLogger<FirstRunWizardOpener>.Instance);

        await opener.OpenAsync();
        await download!;

        await Assert.That(_fixture.Dialogs.Shown.Select(dialog => dialog.Title)).Contains("SteamCMD download stopped");
    }
}