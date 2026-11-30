using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Models;
using QMM.Core.SteamCmd.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenCheckingSteamCmd;

public sealed class FromSettingsWindow : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task AWorkingSteamCmdSaysSo()
    {
        var window = _fixture.CreateSettingsWindow();
        var folder = (FolderSettingViewModel)window.Editors.Single(editor => editor.Key == SettingKey.SteamCmdFolder);

        await window.SteamCmdDownload.CheckCommand.ExecuteAsync(null);

        await Assert.That(_fixture.SteamCmdCheck.Folders.Single()).IsEqualTo(folder.Text);
        await Assert.That(window.SteamCmdDownload.Status).IsEqualTo($"SteamCMD in {folder.Text} works.");
        await Assert.That(window.SteamCmdDownload.HasFailed).IsFalse();
        await Assert.That(window.SteamCmdDownload.IsRunning).IsFalse();
        await Assert.That(_fixture.SteamCmd.Folders).IsEmpty();
    }

    [Test]
    public async Task ABrokenSteamCmdShowsTheProblemAndHint()
    {
        _fixture.SteamCmdCheck.Problem = new SteamCmdProblem("SteamCMD can't start.", "Install lib32gcc-s1.");
        var window = _fixture.CreateSettingsWindow();

        await window.SteamCmdDownload.CheckCommand.ExecuteAsync(null);

        await Assert.That(window.SteamCmdDownload.HasFailed).IsTrue();
        await Assert.That(window.SteamCmdDownload.Status).IsEqualTo("SteamCMD can't start. Install lib32gcc-s1.");
    }

    [Test]
    public async Task CancellingStopsTheCheck()
    {
        _fixture.SteamCmdCheck.Gate = new TaskCompletionSource();
        var window = _fixture.CreateSettingsWindow();

        var check = window.SteamCmdDownload.CheckCommand.ExecuteAsync(null);
        var runningBefore = window.SteamCmdDownload.IsRunning;
        var downloadAllowed = window.SteamCmdDownload.DownloadCommand.CanExecute(null);
        window.SteamCmdDownload.CancelCommand.Execute(null);
        await check;

        await Assert.That(runningBefore).IsTrue();
        await Assert.That(downloadAllowed).IsFalse();
        await Assert.That(window.SteamCmdDownload.Status).IsEqualTo("Check cancelled.");
        await Assert.That(window.SteamCmdDownload.IsRunning).IsFalse();
    }
}