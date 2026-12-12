using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.SteamCmd.ViewModels;
using QMM.Core.AppData.Abstractions;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenClosingTheFormWhileSteamCmdRuns;

/// <summary>
/// Review PA-A4: a run the user stopped with Cancel, whose end only comes after the window was closed (SteamCMD takes
/// a moment to stop), was reported as stopped because the window closed. Who cancelled first decides.
/// </summary>
public class ForCancelPressedBeforeTheClose
{
    private readonly ISteamCmdBootstrapper _bootstrapper = Substitute.For<ISteamCmdBootstrapper>();
    private readonly ISteamCmdHealthChecker _checker = Substitute.For<ISteamCmdHealthChecker>();
    private readonly RecordingDialogService _dialogs = new();
    private readonly TaskCompletionSource _stopped = new();

    public ForCancelPressedBeforeTheClose()
    {
        // Like the real check: the token is only seen once SteamCMD has ended.
        _checker.CheckAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(async call =>
        {
            await _stopped.Task;
            call.Arg<CancellationToken>().ThrowIfCancellationRequested();
            return new SteamCmdCheckResult(null);
        });
    }

    [Test]
    public async Task ShowsNoMessage()
    {
        var download = Create();
        var check = download.CheckCommand.ExecuteAsync(null);

        download.CancelCommand.Execute(null);
        var closing = download.StopForClosedWindowAsync();
        _stopped.SetResult();
        await check;
        await closing;

        await Assert.That(download.Status).IsEqualTo("Check cancelled.");
        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task ButAClosedWindowAlone_IsStillReported()
    {
        var download = Create();
        var check = download.CheckCommand.ExecuteAsync(null);

        var closing = download.StopForClosedWindowAsync();
        _stopped.SetResult();
        await check;
        await closing;

        await Assert.That(_dialogs.Shown.Single().Title).IsEqualTo("SteamCMD check stopped");
    }

    private SteamCmdDownloadViewModel Create()
    {
        var download = new SteamCmdDownloadViewModel(
            _bootstrapper,
            _checker,
            Substitute.For<IAppDataPaths>(),
            new ImmediateUiDispatcher(),
            _dialogs,
            NullLogger<SteamCmdDownloadViewModel>.Instance);
        download.Attach(() => "steamcmd");
        return download;
    }
}