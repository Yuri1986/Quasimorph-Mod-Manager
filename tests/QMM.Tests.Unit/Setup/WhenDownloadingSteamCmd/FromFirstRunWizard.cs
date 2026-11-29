using QMM.Core.SteamCmd.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Setup.WhenDownloadingSteamCmd;

public sealed class FromFirstRunWizard : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task TheDefaultFolderBecomesValid()
    {
        var wizard = _fixture.CreateWizard();
        var before = wizard.SteamCmdFolder.IsValid;

        await wizard.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);

        var defaultFolder = _fixture.FileSystem.Path.Combine(_fixture.AppData, "steamcmd");
        await Assert.That(before).IsFalse();
        await Assert.That(_fixture.SteamCmd.Folders).IsEquivalentTo([defaultFolder]);
        await Assert.That(wizard.SteamCmdFolder.IsValid).IsTrue();
        await Assert.That(wizard.SteamCmdFolder.StatusSymbol).IsEqualTo("✓");
        await Assert.That(wizard.SteamCmdDownload.Status).IsEqualTo($"SteamCMD is ready in {defaultFolder}.");
        await Assert.That(wizard.SteamCmdDownload.IsRunning).IsFalse();
    }

    [Test]
    public async Task ItInstallsIntoTheFolderInTheBox()
    {
        var wizard = _fixture.CreateWizard();
        var custom = _fixture.FileSystem.Path.Combine(_fixture.Root, "my steamcmd");
        wizard.SteamCmdFolder.Text = custom;

        await wizard.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);

        await Assert.That(_fixture.SteamCmd.Folders).IsEquivalentTo([custom]);
        await Assert.That(wizard.SteamCmdFolder.IsValid).IsTrue();
    }

    [Test]
    public async Task AnEmptyBoxUsesTheDefaultAndShowsIt()
    {
        var wizard = _fixture.CreateWizard();
        wizard.SteamCmdFolder.Text = string.Empty;

        await wizard.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);

        await Assert.That(wizard.SteamCmdFolder.Text).IsEqualTo(_fixture.FileSystem.Path.Combine(_fixture.AppData, "steamcmd"));
        await Assert.That(wizard.SteamCmdFolder.IsValid).IsTrue();
    }

    [Test]
    public async Task AFailureShowsTheProblemAndHint()
    {
        _fixture.SteamCmd.Problem = new SteamCmdProblem("SteamCMD can't start.", "Install lib32gcc-s1.");
        var wizard = _fixture.CreateWizard();

        await wizard.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);

        await Assert.That(wizard.SteamCmdDownload.HasFailed).IsTrue();
        await Assert.That(wizard.SteamCmdDownload.Status).IsEqualTo("SteamCMD can't start. Install lib32gcc-s1.");
        await Assert.That(wizard.SteamCmdFolder.IsValid).IsFalse();
    }

    [Test]
    public async Task ProgressIsShownWhileItRuns()
    {
        _fixture.SteamCmd.ProgressToReport = [new SteamCmdBootstrapProgress(SteamCmdBootstrapStage.Downloading, 0.5)];
        _fixture.SteamCmd.Gate = new TaskCompletionSource();
        var wizard = _fixture.CreateWizard();

        var running = wizard.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);
        var isRunning = wizard.SteamCmdDownload.IsRunning;
        var progressPercent = wizard.SteamCmdDownload.ProgressPercent;
        var status = wizard.SteamCmdDownload.Status;
        var canDownload = wizard.SteamCmdDownload.DownloadCommand.CanExecute(null);
        _fixture.SteamCmd.Gate.SetResult();
        await running;

        await Assert.That(isRunning).IsTrue();
        await Assert.That(progressPercent).IsEqualTo(50.0);
        await Assert.That(status).IsEqualTo("Downloading SteamCMD...");
        await Assert.That(canDownload).IsFalse();
        await Assert.That(wizard.SteamCmdDownload.ProgressPercent).IsEqualTo(0.0);
    }

    [Test]
    public async Task CancelStopsIt()
    {
        _fixture.SteamCmd.Gate = new TaskCompletionSource();
        var wizard = _fixture.CreateWizard();

        var running = wizard.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);
        wizard.SteamCmdDownload.CancelCommand.Execute(null);
        await running;

        await Assert.That(wizard.SteamCmdDownload.Status).IsEqualTo("Download cancelled.");
        await Assert.That(wizard.SteamCmdDownload.IsRunning).IsFalse();
        await Assert.That(wizard.SteamCmdFolder.IsValid).IsFalse();
    }

    [Test]
    public async Task SkipAfterADownloadKeepsTheDefaultOutOfSettingsFile()
    {
        var wizard = _fixture.CreateWizard();
        await wizard.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);

        await ((CommunityToolkit.Mvvm.Input.IAsyncRelayCommand)wizard.SkipCommand).ExecuteAsync(null);

        await Assert.That(_fixture.ReadSettingsFile() ?? string.Empty).DoesNotContain("steamCmdFolder");
    }
}