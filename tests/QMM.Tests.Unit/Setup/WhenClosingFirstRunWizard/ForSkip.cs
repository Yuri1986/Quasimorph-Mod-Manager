using CommunityToolkit.Mvvm.Input;

using QMM.Core.GameDetection.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Setup.WhenClosingFirstRunWizard;

// Spec acceptance test 2 (wizard part): skipping with no game data folder saves the rest.
public sealed class ForSkip : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task SavesOnlyTheValidFolders()
    {
        var game = _fixture.CreateGameFolder();
        _fixture.GameLocator.Candidates = [new DetectedFolder(game, DetectionSource.GogRegistry)];
        var wizard = _fixture.CreateWizard();
        await wizard.DetectAsync();
        wizard.GameDataFolder.Text = _fixture.CreateFolder("NotGameData");

        await ((IAsyncRelayCommand)wizard.SkipCommand).ExecuteAsync(null);

        var json = _fixture.ReadSettingsFile()!;
        await Assert.That(wizard.Result).IsFalse();
        await Assert.That(json).Contains(System.Text.Json.JsonSerializer.Serialize(game));
        await Assert.That(json).DoesNotContain("gameDataFolder");
    }

    [Test]
    public async Task WithNothingValidWritesNoFile()
    {
        var wizard = _fixture.CreateWizard();
        await wizard.DetectAsync();

        await ((IAsyncRelayCommand)wizard.SkipCommand).ExecuteAsync(null);

        await Assert.That(_fixture.ReadSettingsFile()).IsNull();
    }
}