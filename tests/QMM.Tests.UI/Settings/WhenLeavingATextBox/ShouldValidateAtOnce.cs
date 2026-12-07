using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;

using QMM.App.Settings.Models;
using QMM.App.Settings.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.UI.Settings.WhenLeavingATextBox;

// Typing validates once it pauses (the fixture's debouncer holds it until the test lets it pass); moving the focus
// out of a plain text box (not a folder box) validates at once.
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
        _fixture.Debouncer.RunsAtOnce = false;
        var viewModel = _fixture.CreateSettingsWindow();

        var result = await _session.Dispatch(() =>
        {
            var window = new Window { Content = new SettingsWindowView { DataContext = viewModel } };
            window.Show();
            viewModel.Sections.Single(section => section.Id == SettingsSectionId.Logging).PickCommand.Execute(null);
            window.UpdateLayout();
            var box = Find<TextBox>(window, "Setting.LogRetentionDays.Text");
            box.Focus();
            box.Text = "two weeks";
            window.UpdateLayout();
            var whileTyping = Find<TextBlock>(window, "Setting.LogRetentionDays.Status").Text;

            Find<TextBox>(window, "Setting.LogFileSizeLimitBytes.Text").Focus();
            window.UpdateLayout();
            var afterLeaving = Find<TextBlock>(window, "Setting.LogRetentionDays.Status").Text;

            window.Close();
            return (whileTyping, afterLeaving);
        });

        await Assert.That(result.whileTyping).IsEqualTo("✓");
        await Assert.That(result.afterLeaving).IsEqualTo("✗");
        await Assert.That(_fixture.Debouncer.IsPending).IsFalse();
    }
}