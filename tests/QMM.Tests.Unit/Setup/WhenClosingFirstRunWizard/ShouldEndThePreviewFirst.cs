using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Setup.Services;
using QMM.App.Setup.ViewModels;
using QMM.App.Threading.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Setup.Services;

namespace QMM.Tests.Unit.Setup.WhenClosingFirstRunWizard;

/// <summary>
/// The unsaved look preview ends as soon as the wizard closes, before the opener waits for a SteamCMD run the close
/// stopped, so the previewed look doesn't stay on screen while that run winds down.
/// </summary>
public sealed class ShouldEndThePreviewFirst : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task BeforeWaitingForAStoppedSteamCmdRun()
    {
        _fixture.SteamCmd.Gate = new TaskCompletionSource();
        _fixture.SteamCmd.IgnoresCancellation = true;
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

        var opening = opener.OpenAsync();
        await Assert.That(opening.IsCompleted).IsFalse();
        await Assert.That(_fixture.Appearance.EndPreviewCount).IsEqualTo(1);

        _fixture.SteamCmd.Gate.SetResult();
        await opening;
        await download!;

        await Assert.That(_fixture.Appearance.EndPreviewCount).IsEqualTo(1);
    }
}