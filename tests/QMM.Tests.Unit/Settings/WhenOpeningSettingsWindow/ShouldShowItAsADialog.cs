using NSubstitute;

using QMM.App.Settings.Models;
using QMM.App.Settings.Services;
using QMM.App.Settings.ViewModels;
using QMM.App.Threading.Services;
using QMM.Core.DesktopIntegration.Models;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Setup.Services;

namespace QMM.Tests.Unit.Settings.WhenOpeningSettingsWindow;

public sealed class ShouldShowItAsADialog : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();
    private readonly RecordingDialogService _dialogs = new();
    private readonly RecordingWizardOpener _wizard = new();

    public void Dispose() => _fixture.Dispose();

    private SettingsWindowOpener CreateOpener() => new(_fixture.CreateSettingsWindow, _dialogs, _wizard, new ExclusiveGate());

    [Test]
    public async Task WithANewViewModel()
    {
        await CreateOpener().OpenAsync();

        await Assert.That(_dialogs.Shown.Single().ViewModel).IsTypeOf<SettingsWindowViewModel>();
        await Assert.That(_wizard.OpenCount).IsEqualTo(0);
    }

    [Test]
    public async Task AndRaiseClosedOnceItCloses()
    {
        var opener = CreateOpener();
        var closed = 0;
        opener.Closed += (_, _) => closed++;

        await opener.OpenAsync();

        await Assert.That(closed).IsEqualTo(1);
    }

    [Test]
    public async Task ThenTheWizardWhenAskedFor()
    {
        _dialogs.Answer(SettingsWindowResult.RunWizard);

        await CreateOpener().OpenAsync();

        await Assert.That(_wizard.OpenCount).IsEqualTo(1);
    }

    [Test]
    public async Task OnlyOnceAtATime()
    {
        var dialogs = Substitute.For<QMM.App.Dialogs.Abstractions.IDialogService>();
        var closed = new TaskCompletionSource<SettingsWindowResult>();
        dialogs.ShowDialogAsync(Arg.Any<QMM.App.Dialogs.ViewModels.DialogViewModel<SettingsWindowResult>>())
            .Returns(closed.Task);
        var opener = new SettingsWindowOpener(_fixture.CreateSettingsWindow, dialogs, _wizard, new ExclusiveGate());

        var first = opener.OpenAsync();
        await opener.OpenAsync();
        closed.SetResult(SettingsWindowResult.Closed);
        await first;

        await dialogs.Received(1)
            .ShowDialogAsync(Arg.Any<QMM.App.Dialogs.ViewModels.DialogViewModel<SettingsWindowResult>>());
    }

    [Test]
    public async Task WithTheDesktopEntriesThatExist()
    {
        _fixture.Desktop.IsAvailable = true;
        _fixture.Desktop.State = new DesktopIntegrationState(MenuEntry: true, DesktopShortcut: false);
        DesktopIntegrationState? shown = null;
        _dialogs.AnswerDialog<SettingsWindowViewModel>(window =>
        {
            shown = new DesktopIntegrationState(window.DesktopIntegration.MenuEntry, window.DesktopIntegration.DesktopShortcut);
            return SettingsWindowResult.Closed;
        });

        await CreateOpener().OpenAsync();

        await Assert.That(shown).IsEqualTo(new DesktopIntegrationState(true, false));
    }
}