using QMM.Core.GameDetection.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Setup.WhenRunningFirstRunWizard;

public sealed class ForMissingModsFolder : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task OffersToCreateItAndCreatesIt()
    {
        var game = _fixture.CreateGameFolder(withMods: false);
        _fixture.GameLocator.Candidates = [new DetectedFolder(game, DetectionSource.GogRegistry)];
        var wizard = _fixture.CreateWizard();
        await wizard.DetectAsync();
        var offered = wizard.ModsFolder.CanCreateFolder;

        wizard.ModsFolder.CreateFolderCommand.Execute(null);

        await Assert.That(offered).IsTrue();
        await Assert.That(_fixture.FileSystem.Directory.Exists(Path.Combine(game, "mods"))).IsTrue();
        await Assert.That(wizard.ModsFolder.IsValid).IsTrue();
        await Assert.That(wizard.ModsFolder.CanCreateFolder).IsFalse();
    }
}