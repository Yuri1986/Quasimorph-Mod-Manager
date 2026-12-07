using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Settings.Models;
using QMM.App.Settings.Services;
using QMM.App.Settings.ViewModels;
using QMM.App.Setup.Services;
using QMM.App.Setup.ViewModels;
using QMM.App.SteamCmd.ViewModels;
using QMM.App.Threading.Services;
using QMM.Core.AppData.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Setup.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenClosingTheFormWhileSteamCmdRuns;

/// <summary>
/// Spec "First-run wizard" and "Settings window": closing the window while "Download SteamCMD" or "Check SteamCMD"
/// runs cancels it (as Cancel does) and says so once, after the run has ended and before the opener goes on; closing
/// it while nothing runs, or when the run finishes anyway, shows nothing.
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

        await window.OnWindowClosedAsync();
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

        await wizard.OnWindowClosedAsync();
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

        await window.OnWindowClosedAsync();

        await Assert.That(_fixture.Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task AFinishedDownload_ShowsNothingWhenTheWindowCloses()
    {
        var window = _fixture.CreateSettingsWindow();
        await window.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);

        await window.OnWindowClosedAsync();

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

        await new SettingsWindowOpener(_fixture.CreateSettingsWindow, _fixture.Dialogs, new RecordingWizardOpener(), new ExclusiveGate()).OpenAsync();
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
            new RecordingWizardFollowUp(),
            new ExclusiveGate(),
            NullLogger<FirstRunWizardOpener>.Instance);

        await opener.OpenAsync();
        await download!;

        await Assert.That(_fixture.Dialogs.Shown.Select(dialog => dialog.Title)).Contains("SteamCMD download stopped");
    }

    [Test]
    public async Task ADownloadThatFinishesAnyway_LeavesTheClosedFormAlone_AndShowsNothing()
    {
        _fixture.SteamCmd.Gate = new TaskCompletionSource();
        _fixture.SteamCmd.IgnoresCancellation = true;
        var window = _fixture.CreateSettingsWindow();
        var folder = (FolderSettingViewModel)window.Editors.Single(editor => editor.Key == SettingKey.SteamCmdFolder);
        var textBefore = folder.Text;
        var installed = 0;
        window.SteamCmdDownload.Installed += (_, _) => installed++;
        var download = window.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);

        var closing = window.OnWindowClosedAsync();
        await Assert.That(closing.IsCompleted).IsFalse();
        _fixture.SteamCmd.Gate.SetResult();
        await closing;
        await download;

        await Assert.That(window.SteamCmdDownload.Status).StartsWith("SteamCMD is ready in ");
        await Assert.That(installed).IsEqualTo(0);
        await Assert.That(folder.Text).IsEqualTo(textBefore);
        await Assert.That(_fixture.Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task TheClose_CompletesOnlyAfterTheRunEnded_AndTheUserWasTold()
    {
        _fixture.SteamCmd.Gate = new TaskCompletionSource();
        var window = _fixture.CreateSettingsWindow();
        var download = window.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);

        await window.OnWindowClosedAsync();

        await Assert.That(download.IsCompleted).IsTrue();
        await Assert.That(_fixture.Dialogs.Shown.Single().Title).IsEqualTo("SteamCMD download stopped");
    }

    [Test]
    public async Task AMessageThatCannotBeShown_IsLogged_NotThrown()
    {
        _fixture.SteamCmd.Gate = new TaskCompletionSource();
        var failure = new InvalidOperationException("no window");
        var dialogs = Substitute.For<IDialogService>();
        dialogs.ShowMessageAsync(Arg.Any<string>(), Arg.Any<string>()).ThrowsAsync(failure);
        var logger = new FakeLogger<SteamCmdDownloadViewModel>();
        var download = new SteamCmdDownloadViewModel(
            _fixture.SteamCmd,
            _fixture.SteamCmdCheck,
            _fixture.Services.GetRequiredService<IAppDataPaths>(),
            new ImmediateUiDispatcher(),
            dialogs,
            logger);
        var running = download.DownloadCommand.ExecuteAsync(null);

        await download.StopForClosedWindowAsync();
        await running;

        var error = logger.Collector.GetSnapshot().Single(record => record.Level == LogLevel.Error);
        await Assert.That(error.Exception).IsSameReferenceAs(failure);
        await Assert.That(error.Message).IsEqualTo("Could not say that the SteamCMD download was stopped");
    }

    [Test]
    public async Task RunFirstRunWizard_OpensTheWizardOnlyAfterTheUserWasTold()
    {
        _fixture.SteamCmd.Gate = new TaskCompletionSource();
        Task? download = null;
        _fixture.Dialogs.AnswerDialog<SettingsWindowViewModel>(window =>
        {
            download = window.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);
            return SettingsWindowResult.RunWizard;
        });
        var wizard = new RecordingWizardOpener();
        string[] shownWhenTheWizardOpened = [];
        wizard.Opening = () => shownWhenTheWizardOpened = [.. _fixture.Dialogs.Shown.Select(dialog => dialog.Title)];

        await new SettingsWindowOpener(_fixture.CreateSettingsWindow, _fixture.Dialogs, wizard, new ExclusiveGate()).OpenAsync();
        await download!;

        await Assert.That(wizard.OpenCount).IsEqualTo(1);
        await Assert.That(shownWhenTheWizardOpened).Contains("SteamCMD download stopped");
    }
}