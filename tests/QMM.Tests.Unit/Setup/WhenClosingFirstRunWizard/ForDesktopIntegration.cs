using CommunityToolkit.Mvvm.Input;

using QMM.App.Setup.ViewModels;
using QMM.Core.DesktopIntegration.Models;
using QMM.Core.GameDetection.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Setup.WhenClosingFirstRunWizard;

public sealed class ForDesktopIntegration : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task FinishAddsTheProposedMenuEntryAndDesktopShortcut()
    {
        _fixture.Desktop.IsAvailable = true;
        var wizard = await CreateWizardWithValidFoldersAsync();

        await ((IAsyncRelayCommand)wizard.FinishCommand).ExecuteAsync(null);

        await Assert.That(_fixture.Desktop.Applied).IsEquivalentTo([DesktopIntegrationState.Proposed]);
    }

    [Test]
    public async Task AFailedEntryIsReported_ButTheWizardStillCloses()
    {
        _fixture.Desktop.IsAvailable = true;
        _fixture.Desktop.Failure = new IOException("Disk full.");
        var wizard = await CreateWizardWithValidFoldersAsync();
        var closed = false;
        wizard.CloseRequested += (_, _) => closed = true;

        await ((IAsyncRelayCommand)wizard.FinishCommand).ExecuteAsync(null);

        await Assert.That(closed).IsTrue();
        await Assert.That(_fixture.Dialogs.Shown.Single().Title).IsEqualTo("Can't change the desktop entries");
    }

    [Test]
    public async Task WhereUnavailable_NothingIsApplied()
    {
        var wizard = await CreateWizardWithValidFoldersAsync();

        await ((IAsyncRelayCommand)wizard.FinishCommand).ExecuteAsync(null);

        await Assert.That(_fixture.Desktop.Applied).IsEmpty();
    }

    // "Finish" needs the game, mods and game data folders valid.
    private async Task<FirstRunWizardViewModel> CreateWizardWithValidFoldersAsync()
    {
        _fixture.GameLocator.Candidates = [new DetectedFolder(_fixture.CreateGameFolder(), DetectionSource.GogRegistry)];
        _fixture.GameDataLocator.Candidates =
            [new DetectedFolder(_fixture.CreateGameDataFolder(), DetectionSource.WindowsLocalLow)];
        var wizard = _fixture.CreateWizard();
        await wizard.DetectAsync();
        return wizard;
    }
}