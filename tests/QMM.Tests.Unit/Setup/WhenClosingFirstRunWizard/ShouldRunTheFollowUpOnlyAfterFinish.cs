using QMM.App.Setup.Abstractions;
using QMM.App.Setup.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Setup.Services;

namespace QMM.Tests.Unit.Setup.WhenClosingFirstRunWizard;

/// <summary>
/// The library scans again after the wizard was finished (acceptance test 1: after Finish, every existing mod is
/// listed); found by E2E scenario S01, where the startup scan had been skipped while the settings were invalid. The
/// opener awaits that follow-up, so whatever comes after the wizard waits for the scan.
/// </summary>
public sealed class ShouldRunTheFollowUpOnlyAfterFinish : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();
    private readonly RecordingWizardFollowUp _followUp = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task WhenTheWizardIsFinished()
    {
        _fixture.Dialogs.Answer(true);

        await CreateOpener(_followUp).OpenAsync();

        await Assert.That(_followUp.RunCount).IsEqualTo(1);
    }

    [Test]
    public async Task WithTheCallersToken()
    {
        // Review PA-A1: the startup token reaches the scan and sync offer after the wizard, so an exit stops them.
        _fixture.Dialogs.Answer(true);
        using var exiting = new CancellationTokenSource();

        await CreateOpener(_followUp).OpenAsync(exiting.Token);

        await Assert.That(_followUp.LastToken).IsEqualTo(exiting.Token);
    }

    [Test]
    public async Task NotWhenTheWizardIsSkipped()
    {
        _fixture.Dialogs.Answer(false);

        await CreateOpener(_followUp).OpenAsync();

        await Assert.That(_followUp.RunCount).IsEqualTo(0);
        await Assert.That(_fixture.Appearance.EndPreviewCount).IsEqualTo(1);
    }

    [Test]
    public async Task AndCompleteOnlyAfterTheFollowUpFinished()
    {
        _fixture.Dialogs.Answer(true);
        var followUp = new GatedFollowUp();

        var opening = CreateOpener(followUp).OpenAsync();
        await Assert.That(opening.IsCompleted).IsFalse();
        followUp.Gate.SetResult();
        await opening;

        await Assert.That(opening.IsCompletedSuccessfully).IsTrue();
    }

    private FirstRunWizardOpener CreateOpener(IFirstRunWizardFollowUp followUp) => _fixture.CreateWizardOpener(followUp);

    private sealed class GatedFollowUp : IFirstRunWizardFollowUp
    {
        public TaskCompletionSource Gate { get; } = new();

        public Task RunAsync(CancellationToken cancellationToken = default) => Gate.Task;
    }
}