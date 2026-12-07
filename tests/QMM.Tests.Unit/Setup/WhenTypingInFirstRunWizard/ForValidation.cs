using CommunityToolkit.Mvvm.Input;

using QMM.App.Setup.Models;
using QMM.App.Setup.ViewModels;
using QMM.Core.GameDetection.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Setup.WhenTypingInFirstRunWizard;

// Typing validates once it pauses; every action that reads the result validates first.
public sealed class ForValidation : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task DetectedFoldersAreValidatedAtOnce()
    {
        var wizard = await CreateWizardAsync(withMods: true);

        await Assert.That(_fixture.Debouncer.IsPending).IsFalse();
        await Assert.That(wizard.CanFinish).IsTrue();
    }

    [Test]
    public async Task FinishValidatesFirst_AndDoesNothingWhenTheTypedGameFolderIsMissing()
    {
        var wizard = await CreateWizardAsync(withMods: true);
        var closed = false;
        wizard.CloseRequested += (_, _) => closed = true;

        wizard.GameFolder.Text = Path.Combine(_fixture.Root, "missing");
        var enabledWhileTyping = wizard.FinishCommand.CanExecute(null);
        await ((IAsyncRelayCommand)wizard.FinishCommand).ExecuteAsync(null);

        await Assert.That(enabledWhileTyping).IsTrue();
        await Assert.That(closed).IsFalse();
        await Assert.That(wizard.CanFinish).IsFalse();
        await Assert.That(_fixture.ReadSettingsFile()).IsNull();
    }

    [Test]
    public async Task CreateFolderUsesTheTypedGameFolder()
    {
        var wizard = await CreateWizardAsync(withMods: false);
        var detected = wizard.GameFolder.Text;
        var typed = _fixture.CreateGameFolder("Typed", withMods: false);

        wizard.GameFolder.Text = typed;
        wizard.ModsFolder.CreateFolderCommand.Execute(null);

        await Assert.That(_fixture.FileSystem.Directory.Exists(Path.Combine(typed, "mods"))).IsTrue();
        await Assert.That(_fixture.FileSystem.Directory.Exists(Path.Combine(detected, "mods"))).IsFalse();
        await Assert.That(wizard.ModsFolder.IsValid).IsTrue();
    }

    [Test]
    public async Task MovingToAnotherStepValidatesFirst()
    {
        var wizard = await CreateWizardAsync(withMods: true);
        wizard.GoTo(WizardStep.Game);

        wizard.GameFolder.Text = Path.Combine(_fixture.Root, "missing");
        wizard.GoTo(WizardStep.Ready);

        await Assert.That(_fixture.Debouncer.IsPending).IsFalse();
        await Assert.That(wizard.Summary.Single(row => row.Label == "Game folder").IsOk).IsFalse();
    }

    [Test]
    public async Task OpenValidatesFirst_AndDoesNotOpenAMissingFolder()
    {
        var wizard = await CreateWizardAsync(withMods: true);

        wizard.GameFolder.Text = Path.Combine(_fixture.Root, "missing");
        var enabledWhileTyping = wizard.GameFolder.OpenCommand.CanExecute(null);
        await wizard.GameFolder.OpenCommand.ExecuteAsync(null);

        await Assert.That(enabledWhileTyping).IsTrue();
        await Assert.That(_fixture.Folders.Opened).IsEmpty();
        await Assert.That(wizard.GameFolder.IsValid).IsFalse();
    }

    [Test]
    public async Task APickedFolderIsValidatedAtOnce()
    {
        var wizard = await CreateWizardAsync(withMods: true);
        var other = _fixture.CreateGameFolder("Other");
        _fixture.Picker.Answer(other);

        await ((IAsyncRelayCommand)wizard.GameFolder.BrowseCommand).ExecuteAsync(null);

        await Assert.That(_fixture.Debouncer.IsPending).IsFalse();
        await Assert.That(wizard.GameFolder.Text).IsEqualTo(other);
        await Assert.That(wizard.GameFolder.IsValid).IsTrue();
    }

    // The game and game data folders are detected; typing is held until the test lets the delay pass.
    private async Task<FirstRunWizardViewModel> CreateWizardAsync(bool withMods)
    {
        _fixture.GameLocator.Candidates =
            [new DetectedFolder(_fixture.CreateGameFolder(withMods: withMods), DetectionSource.GogRegistry)];
        _fixture.GameDataLocator.Candidates =
            [new DetectedFolder(_fixture.CreateGameDataFolder(), DetectionSource.WindowsLocalLow)];
        _fixture.Debouncer.RunsAtOnce = false;
        var wizard = _fixture.CreateWizard();
        await wizard.DetectAsync();
        return wizard;
    }
}