using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Setup.Services;
using QMM.App.Setup.ViewModels;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Setup.WhenClosingFirstRunWizard;

/// <summary>
/// The library scans again when the wizard raises Finished (acceptance test 1: after Finish, every existing mod is
/// listed); found by E2E scenario S01, where the startup scan had been skipped while the settings were invalid.
/// </summary>
public sealed class ShouldRaiseFinishedOnlyAfterFinish : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task WhenTheWizardIsFinished()
    {
        _fixture.Dialogs.Answer(true);
        var opener = CreateOpener();
        var raised = 0;
        opener.Finished += (_, _) => raised++;

        await opener.OpenAsync();

        await Assert.That(raised).IsEqualTo(1);
    }

    [Test]
    public async Task NotWhenTheWizardIsSkipped()
    {
        _fixture.Dialogs.Answer(false);
        var opener = CreateOpener();
        var raised = 0;
        opener.Finished += (_, _) => raised++;

        await opener.OpenAsync();

        await Assert.That(raised).IsEqualTo(0);
        await Assert.That(_fixture.Appearance.EndPreviewCount).IsEqualTo(1);
    }

    private FirstRunWizardOpener CreateOpener() => new(
        () => _fixture.Services.GetRequiredService<FirstRunWizardViewModel>(),
        _fixture.Dialogs,
        _fixture.Appearance,
        NullLogger<FirstRunWizardOpener>.Instance);
}