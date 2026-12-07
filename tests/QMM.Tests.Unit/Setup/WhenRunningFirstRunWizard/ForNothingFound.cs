using QMM.Core.GameDetection.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Setup.WhenRunningFirstRunWizard;

public sealed class ForNothingFound : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task MarksTheFoldersAndBlocksFinish()
    {
        var wizard = _fixture.CreateWizard();

        await wizard.DetectAsync();

        await Assert.That(wizard.GameFolder.StatusSymbol).IsEqualTo("✗");
        await Assert.That(wizard.GameFolder.Reason).IsEqualTo("Game folder: not set");
        await Assert.That(wizard.GameDataFolder.StatusSymbol).IsEqualTo("✗");
        await Assert.That(wizard.FinishCommand.CanExecute(null)).IsFalse();
        await Assert.That(wizard.SkipCommand.CanExecute(null)).IsTrue();
    }

    [Test]
    public async Task PickingAFolderValidatesItLive()
    {
        var game = _fixture.CreateGameFolder();
        var notAGame = _fixture.CreateFolder("Downloads");
        _fixture.Picker.Answer(notAGame).Answer(game);
        var wizard = _fixture.CreateWizard();

        wizard.GameFolder.BrowseCommand.Execute(null);
        var reasonForWrongFolder = wizard.GameFolder.Reason;
        wizard.GameFolder.BrowseCommand.Execute(null);

        await Assert.That(reasonForWrongFolder).IsEqualTo(
            $"Game folder: {notAGame} doesn't contain Quasimorph_Data with Quasimorph.exe or Quasimorph.x86_64");
        await Assert.That(wizard.GameFolder.Text).IsEqualTo(game);
        await Assert.That(wizard.GameFolder.IsValid).IsTrue();
    }

    [Test]
    public async Task DetectAgainTakesWhatIsFoundLater()
    {
        var wizard = _fixture.CreateWizard();
        await wizard.DetectAsync();
        var game = _fixture.CreateGameFolder();
        _fixture.GameLocator.Candidates = [new DetectedFolder(game, DetectionSource.GogRegistry)];

        await wizard.GameFolder.DetectCommand.ExecuteAsync(null);

        await Assert.That(wizard.GameFolder.Text).IsEqualTo(game);
        await Assert.That(wizard.GameFolder.IsValid).IsTrue();
        await Assert.That(_fixture.GameLocator.CallCount).IsEqualTo(2);
    }

    [Test]
    public async Task OnlyFoldersWithADetectorOfferDetectAgain()
    {
        var wizard = _fixture.CreateWizard();

        await Assert.That(wizard.GameFolder.CanDetect).IsTrue();
        await Assert.That(wizard.GameDataFolder.CanDetect).IsTrue();
        await Assert.That(wizard.ModsFolder.CanDetect).IsFalse();
        await Assert.That(wizard.SteamCmdFolder.CanDetect).IsFalse();
    }
}