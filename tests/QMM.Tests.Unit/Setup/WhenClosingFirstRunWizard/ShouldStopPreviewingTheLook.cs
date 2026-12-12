using QMM.App.Setup.ViewModels;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Setup.Services;

namespace QMM.Tests.Unit.Setup.WhenClosingFirstRunWizard;

/// <summary>
/// The opener disposes the closed wizard, which removes its handlers from the theme and accent editors, so a change
/// after the close previews nothing (review PA-D2).
/// </summary>
public sealed class ShouldStopPreviewingTheLook : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task WhenTheThemeChangesAfterTheClose()
    {
        FirstRunWizardViewModel? shown = null;
        _fixture.Dialogs.AnswerDialog<FirstRunWizardViewModel>(wizard =>
        {
            shown = wizard;
            return false;
        });
        var opener = _fixture.CreateWizardOpener(new RecordingWizardFollowUp());

        await opener.OpenAsync();
        var previews = _fixture.Appearance.Previews.Count;
        shown!.Theme.SelectedOption = shown.Theme.Options.First(option => option != shown.Theme.SelectedOption);

        await Assert.That(_fixture.Appearance.Previews.Count).IsEqualTo(previews);
    }

    [Test]
    public async Task ButPreviewsWhileItIsOpen()
    {
        var wizard = _fixture.CreateWizard();
        var previews = _fixture.Appearance.Previews.Count;

        wizard.Theme.SelectedOption = wizard.Theme.Options.First(option => option != wizard.Theme.SelectedOption);

        await Assert.That(_fixture.Appearance.Previews.Count).IsEqualTo(previews + 1);
    }
}