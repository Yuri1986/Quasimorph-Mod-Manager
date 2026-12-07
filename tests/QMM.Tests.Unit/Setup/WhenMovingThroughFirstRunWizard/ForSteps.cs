using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Setup.Models;
using QMM.App.Setup.Services;
using QMM.App.Threading.Services;
using QMM.Core.GameDetection.Models;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Setup.Services;

namespace QMM.Tests.Unit.Setup.WhenMovingThroughFirstRunWizard;

public sealed class ForSteps : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task ItStartsOnWelcomeWithStart()
    {
        var wizard = _fixture.CreateWizard();

        await Assert.That(wizard.CurrentStep).IsEqualTo(WizardStep.Welcome);
        await Assert.That(wizard.NextText).IsEqualTo("Start");
        await Assert.That(wizard.BackCommand.CanExecute(null)).IsFalse();
        await Assert.That(wizard.Steps.Select(s => s.Label))
            .IsEquivalentTo(["Welcome", "Find your game", "Get SteamCMD", "Pick a look", "Ready"]);
    }

    [Test]
    public async Task NextAndBackMoveOneStep()
    {
        var wizard = _fixture.CreateWizard();

        wizard.NextCommand.Execute(null);
        wizard.NextCommand.Execute(null);
        var afterTwo = wizard.CurrentStep;
        wizard.BackCommand.Execute(null);

        await Assert.That(afterTwo).IsEqualTo(WizardStep.SteamCmd);
        await Assert.That(wizard.CurrentStep).IsEqualTo(WizardStep.Game);
        await Assert.That(wizard.IsGameStep).IsTrue();
        await Assert.That(wizard.NextText).IsEqualTo("Next");
    }

    [Test]
    public async Task OnReadyNextIsDisabled()
    {
        var wizard = _fixture.CreateWizard();

        wizard.GoTo(WizardStep.Ready);

        await Assert.That(wizard.IsReadyStep).IsTrue();
        await Assert.That(wizard.NextCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task APassedStepWithSomethingMissingShowsAWarningMark()
    {
        var wizard = _fixture.CreateWizard();

        wizard.GoTo(WizardStep.Look);

        await Assert.That(wizard.Steps.Select(s => s.Mark)).IsEquivalentTo(["✓", "!", "!", "4", "5"]);
        await Assert.That(wizard.Steps[3].IsCurrent).IsTrue();
    }

    [Test]
    public async Task APassedCompleteStepShowsATick()
    {
        var game = _fixture.CreateGameFolder();
        var data = _fixture.CreateGameDataFolder();
        _fixture.GameLocator.Candidates = [new DetectedFolder(game, DetectionSource.GogRegistry)];
        _fixture.GameDataLocator.Candidates = [new DetectedFolder(data, DetectionSource.CommonFolder)];
        var wizard = _fixture.CreateWizard();
        await wizard.DetectAsync();

        wizard.GoTo(WizardStep.SteamCmd);

        await Assert.That(wizard.Steps[1].Mark).IsEqualTo("✓");
        await Assert.That(wizard.Steps[1].IsDone).IsTrue();
    }

    [Test]
    public async Task ReadyListsWhatIsMissingAndFixGoesBack()
    {
        var wizard = _fixture.CreateWizard();
        wizard.GoTo(WizardStep.Ready);

        var game = wizard.Summary.Single(r => r.AutomationId == "Wizard.Summary.GameFolder");
        var steamCmd = wizard.Summary.Single(r => r.AutomationId == "Wizard.Summary.SteamCmd");
        steamCmd.FixCommand.Execute(null);

        await Assert.That(wizard.ReadyTitle).IsEqualTo("Almost there");
        await Assert.That(game.IsInvalid).IsTrue();
        await Assert.That(game.CanFix).IsTrue();
        await Assert.That(steamCmd.IsWarning).IsTrue();
        await Assert.That(steamCmd.Symbol).IsEqualTo("⚠");
        await Assert.That(wizard.CurrentStep).IsEqualTo(WizardStep.SteamCmd);
    }

    [Test]
    public async Task PickingALookPreviewsItWithoutSaving()
    {
        var wizard = _fixture.CreateWizard();

        wizard.Theme.SelectedOption = wizard.Theme.Options.Single(o => o.Value == nameof(ThemeSetting.Light));
        wizard.Accent.SelectedOption = wizard.Accent.Options.Single(o => o.Value == nameof(AccentSetting.Teal));

        await Assert.That(_fixture.Appearance.Previews[^1]).IsEqualTo((ThemeSetting.Light, AccentSetting.Teal));
        await Assert.That(_fixture.ReadSettingsFile()).IsNull();
        await Assert.That(wizard.Summary[^1].Value).IsEqualTo("Light theme, teal accent");
    }

    [Test]
    public async Task ClosingTheWizardEndsThePreview()
    {
        var opener = new FirstRunWizardOpener(
            _fixture.CreateWizard,
            _fixture.Dialogs,
            _fixture.Appearance,
            new RecordingWizardFollowUp(),
            new ExclusiveGate(),
            NullLogger<FirstRunWizardOpener>.Instance);

        await opener.OpenAsync();

        await Assert.That(_fixture.Appearance.EndPreviewCount).IsEqualTo(1);
    }
}