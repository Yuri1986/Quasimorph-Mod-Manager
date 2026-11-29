using QMM.Core.GameDetection.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Setup.WhenRunningFirstRunWizard;

public sealed class ForSeveralCandidates : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task WarnsUntilTheUserPicksOne()
    {
        var first = _fixture.CreateGameFolder("First");
        var second = _fixture.CreateGameFolder("Second");
        _fixture.GameLocator.Candidates =
        [
            new DetectedFolder(first, DetectionSource.GogRegistry),
            new DetectedFolder(second, DetectionSource.CommonFolder),
        ];
        var wizard = _fixture.CreateWizard();

        await wizard.DetectAsync();
        var symbolBefore = wizard.GameFolder.StatusSymbol;
        var reasonBefore = wizard.GameFolder.Reason;
        wizard.GameFolder.SelectedCandidate = wizard.GameFolder.Candidates[1];

        await Assert.That(symbolBefore).IsEqualTo("⚠");
        await Assert.That(reasonBefore).IsEqualTo("2 folders found; pick one.");
        await Assert.That(wizard.GameFolder.HasSeveralCandidates).IsTrue();
        await Assert.That(wizard.GameFolder.Text).IsEqualTo(second);
        await Assert.That(wizard.GameFolder.StatusSymbol).IsEqualTo("✓");
        await Assert.That(wizard.GameFolder.Reason).IsNull();
    }

    [Test]
    public async Task TypingAPathAlsoCountsAsAChoice()
    {
        var first = _fixture.CreateGameFolder("First");
        var second = _fixture.CreateGameFolder("Second");
        var typed = _fixture.CreateGameFolder("Typed");
        _fixture.GameLocator.Candidates =
        [
            new DetectedFolder(first, DetectionSource.GogRegistry),
            new DetectedFolder(second, DetectionSource.CommonFolder),
        ];
        var wizard = _fixture.CreateWizard();
        await wizard.DetectAsync();

        wizard.GameFolder.Text = typed;

        await Assert.That(wizard.GameFolder.NeedsPick).IsFalse();
        await Assert.That(wizard.GameFolder.StatusSymbol).IsEqualTo("✓");
    }
}