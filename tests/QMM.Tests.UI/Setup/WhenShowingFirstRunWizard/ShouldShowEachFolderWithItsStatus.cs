using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;

using QMM.App.Setup.Models;
using QMM.App.Setup.Views;
using QMM.Core.GameDetection.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.UI.Setup.WhenShowingFirstRunWizard;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public sealed class ShouldShowEachFolderWithItsStatus : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    private readonly HeadlessSession _session;

    public ShouldShowEachFolderWithItsStatus(HeadlessSession session)
    {
        _session = session;
    }

    public void Dispose() => _fixture.Dispose();

    private static T Find<T>(Window window, string automationId)
        where T : Control =>
        window.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == automationId);

    [Test]
    public async Task AndEnableFinishOnceTheRequiredOnesAreValid()
    {
        var game = _fixture.CreateGameFolder();
        var data = _fixture.CreateGameDataFolder();
        _fixture.GameLocator.Candidates = [new DetectedFolder(game, DetectionSource.GogRegistry)];
        var wizard = _fixture.CreateWizard();
        await wizard.DetectAsync();
        wizard.GoTo(WizardStep.Game);

        var result = await _session.Dispatch(() =>
        {
            var window = new Window { Content = new FirstRunWizardView { DataContext = wizard } };
            window.Show();
            var gameStatus = Find<TextBlock>(window, "Setting.GameFolder.Status").Text;
            var dataStatus = Find<TextBlock>(window, "Setting.GameDataFolder.Status").Text;
            var dataReason = Find<TextBlock>(window, "Setting.GameDataFolder.Reason").Text;
            var finish = Find<Button>(window, "Wizard.Finish");
            var finishBefore = finish.IsEffectivelyEnabled;

            Find<TextBox>(window, "Setting.GameDataFolder.Text").Text = data;
            window.UpdateLayout();
            var status = Find<TextBlock>(window, "Setting.GameDataFolder.Status").Text;
            wizard.GoTo(WizardStep.Ready);
            window.UpdateLayout();
            var after = (status, finish.IsEffectivelyEnabled && finish.IsVisible);

            window.Close();
            return (gameStatus, dataStatus, dataReason, finishBefore, after);
        });

        await Assert.That(result.gameStatus).IsEqualTo("✓");
        await Assert.That(result.dataStatus).IsEqualTo("✗");
        await Assert.That(result.dataReason).IsEqualTo("Game data folder: not set");
        await Assert.That(result.finishBefore).IsFalse();
        await Assert.That(result.after.status).IsEqualTo("✓");
        await Assert.That(result.after.Item2).IsTrue();
    }

    [Test]
    public async Task WithAnAutomationIdOnEveryButtonAndBox()
    {
        var wizard = _fixture.CreateWizard();

        var missing = await _session.Dispatch(() =>
        {
            var window = new Window { Content = new FirstRunWizardView { DataContext = wizard } };
            window.Show();
            var result = window.GetVisualDescendants()
                .Where(c => c is Button or TextBox or ComboBox)
                .Where(c => string.IsNullOrEmpty(AutomationProperties.GetAutomationId((Control)c)))
                .Select(c => c.GetType().Name)
                .ToList();
            window.Close();
            return result;
        });

        await Assert.That(missing).IsEmpty();
    }
}