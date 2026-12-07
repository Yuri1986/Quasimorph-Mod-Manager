using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;

using QMM.App.Setup.Models;
using QMM.App.Setup.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.UI.Setup.WhenLeavingAFolderBox;

// Typing validates once it pauses (the fixture's debouncer holds it until the test lets it pass); moving the focus
// out of the box validates at once.
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public sealed class ShouldValidateAtOnce : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    private readonly HeadlessSession _session;

    public ShouldValidateAtOnce(HeadlessSession session)
    {
        _session = session;
    }

    public void Dispose() => _fixture.Dispose();

    private static T Find<T>(Window window, string automationId)
        where T : Control =>
        window.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == automationId);

    [Test]
    public async Task WithoutWaitingForTypingToPause()
    {
        var data = _fixture.CreateGameDataFolder();
        _fixture.Debouncer.RunsAtOnce = false;
        var wizard = _fixture.CreateWizard();
        await wizard.DetectAsync();
        wizard.GoTo(WizardStep.Game);

        var result = await _session.Dispatch(() =>
        {
            var window = new Window { Content = new FirstRunWizardView { DataContext = wizard } };
            window.Show();
            var box = Find<TextBox>(window, "Setting.GameDataFolder.Text");
            box.Focus();
            box.Text = data;
            window.UpdateLayout();
            var whileTyping = Find<TextBlock>(window, "Setting.GameDataFolder.Status").Text;

            Find<TextBox>(window, "Setting.GameFolder.Text").Focus();
            window.UpdateLayout();
            var afterLeaving = Find<TextBlock>(window, "Setting.GameDataFolder.Status").Text;

            window.Close();
            return (whileTyping, afterLeaving);
        });

        await Assert.That(result.whileTyping).IsEqualTo("✗");
        await Assert.That(result.afterLeaving).IsEqualTo("✓");
        await Assert.That(_fixture.Debouncer.IsPending).IsFalse();
    }
}