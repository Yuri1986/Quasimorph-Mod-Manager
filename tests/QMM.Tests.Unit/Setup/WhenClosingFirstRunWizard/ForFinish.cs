using QMM.Core.GameDetection.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Setup.WhenClosingFirstRunWizard;

public sealed class ForFinish : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task SavesTheDetectedFoldersAndCloses()
    {
        var game = _fixture.CreateGameFolder();
        var data = _fixture.CreateGameDataFolder();
        _fixture.GameLocator.Candidates = [new DetectedFolder(game, DetectionSource.GogRegistry)];
        _fixture.GameDataLocator.Candidates = [new DetectedFolder(data, DetectionSource.WindowsLocalLow)];
        var wizard = _fixture.CreateWizard();
        var closed = false;
        wizard.CloseRequested += (_, _) => closed = true;
        await wizard.DetectAsync();

        await ((CommunityToolkit.Mvvm.Input.IAsyncRelayCommand)wizard.FinishCommand).ExecuteAsync(null);

        var json = _fixture.ReadSettingsFile()!;
        await Assert.That(closed).IsTrue();
        await Assert.That(wizard.Result).IsTrue();
        await Assert.That(json).Contains(System.Text.Json.JsonSerializer.Serialize(game));
        await Assert.That(json).Contains(System.Text.Json.JsonSerializer.Serialize(data));
        // Untouched settings stay out of the file, so their defaults keep applying.
        await Assert.That(json).DoesNotContain("modsFolder");
        await Assert.That(json).DoesNotContain("steamCmdFolder");
    }
}