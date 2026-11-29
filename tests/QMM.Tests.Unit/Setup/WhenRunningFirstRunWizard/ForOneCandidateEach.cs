using QMM.Core.GameDetection.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Setup.WhenRunningFirstRunWizard;

public sealed class ForOneCandidateEach : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task FillsTheFoldersAndAllowsFinish()
    {
        var game = _fixture.CreateGameFolder();
        var data = _fixture.CreateGameDataFolder();
        _fixture.GameLocator.Candidates = [new DetectedFolder(game, DetectionSource.GogRegistry)];
        _fixture.GameDataLocator.Candidates = [new DetectedFolder(data, DetectionSource.WindowsLocalLow)];
        var wizard = _fixture.CreateWizard();

        await wizard.DetectAsync();

        await Assert.That(wizard.GameFolder.Text).IsEqualTo(game);
        await Assert.That(wizard.GameFolder.StatusSymbol).IsEqualTo("✓");
        await Assert.That(wizard.GameDataFolder.Text).IsEqualTo(data);
        await Assert.That(wizard.GameDataFolder.StatusSymbol).IsEqualTo("✓");
        await Assert.That(wizard.ModsFolder.StatusSymbol).IsEqualTo("✓");
        await Assert.That(wizard.CanFinish).IsTrue();
        await Assert.That(wizard.FinishCommand.CanExecute(null)).IsTrue();
    }

    [Test]
    public async Task ShowsTheDerivedModsFolderAsTheHint()
    {
        var game = _fixture.CreateGameFolder();
        _fixture.GameLocator.Candidates = [new DetectedFolder(game, DetectionSource.GogRegistry)];
        var wizard = _fixture.CreateWizard();

        await wizard.DetectAsync();

        await Assert.That(wizard.ModsFolder.Text).IsEmpty();
        await Assert.That(wizard.ModsFolder.Placeholder).IsEqualTo($"Default: {Path.Combine(game, "mods")}");
    }

    [Test]
    public async Task KeepsAFolderTheUserAlreadySet()
    {
        var saved = _fixture.CreateGameFolder("Saved");
        var detected = _fixture.CreateGameFolder("Detected");
        _fixture.WriteSettingsFile(
            $$"""{ "schemaVersion": 1, "gameFolder": {{System.Text.Json.JsonSerializer.Serialize(saved)}} }""");
        _fixture.GameLocator.Candidates = [new DetectedFolder(detected, DetectionSource.CommonFolder)];
        var wizard = _fixture.CreateWizard();

        await wizard.DetectAsync();

        await Assert.That(wizard.GameFolder.Text).IsEqualTo(saved);
    }
}