using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;

using QMM.App.Settings.Models;
using QMM.App.Settings.Views;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.UI.Settings.WhenShowingSettingsWindow;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public sealed class ShouldShowEverySetting : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    private readonly HeadlessSession _session;

    public ShouldShowEverySetting(HeadlessSession session)
    {
        _session = session;
    }

    public void Dispose() => _fixture.Dispose();

    private static List<string> AutomationIds(Window window) =>
        [.. window.GetVisualDescendants().OfType<Control>()
            .Select(AutomationProperties.GetAutomationId)
            .Where(id => !string.IsNullOrEmpty(id))
            .Select(id => id!)];

    private static T Find<T>(Window window, string automationId)
        where T : Control =>
        window.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == automationId);

    [Test]
    public async Task WithAnEditorPerSettingAcrossTheSections()
    {
        var viewModel = _fixture.CreateSettingsWindow();

        var ids = await _session.Dispatch(() =>
        {
            var window = new Window { Content = new SettingsWindowView { DataContext = viewModel } };
            window.Show();
            var result = new List<string>();
            foreach (var section in viewModel.Sections)
            {
                section.PickCommand.Execute(null);
                window.UpdateLayout();
                result.AddRange(AutomationIds(window));
            }

            window.Close();
            return result;
        });

        var missing = Enum.GetValues<SettingKey>().Select(key => $"Setting.{key}").Where(id => !ids.Contains(id));
        await Assert.That(missing).IsEmpty();
        await Assert.That(ids).Contains("Setting.GameFolder.Browse");
        await Assert.That(ids).Contains("Setting.GameFolder.Detect");
        await Assert.That(ids).Contains("Setting.LogLevel.Choice");
        await Assert.That(ids).Contains("Setting.CheckModUpdatesOnStartup.Check");
        await Assert.That(ids).Contains("Settings.RunFirstRunWizard");
        await Assert.That(ids).Contains("Setting.GameFolder.Open");
        await Assert.That(ids).Contains("Setting.Accent.Swatches");
        await Assert.That(ids).Contains("Setting.Theme.Segments");
        await Assert.That(ids).Contains("Settings.Section.Logging");
        await Assert.That(ids).DoesNotContain("Settings.LaunchGame");
    }

    [Test]
    public async Task AndBlockSavingWhileANumberDoesNotParse()
    {
        var viewModel = _fixture.CreateSettingsWindow();

        var (savingBefore, savingAfter, reason) = await _session.Dispatch(() =>
        {
            var window = new Window { Content = new SettingsWindowView { DataContext = viewModel } };
            window.Show();
            viewModel.Sections.Single(section => section.Id == SettingsSectionId.Logging).PickCommand.Execute(null);
            window.UpdateLayout();
            var save = Find<Button>(window, "Settings.Save");
            var before = save.IsEffectivelyEnabled;

            Find<TextBox>(window, "Setting.LogRetentionDays.Text").Text = "two weeks";
            window.UpdateLayout();
            var result = (before, save.IsEffectivelyEnabled,
                Find<TextBlock>(window, "Setting.LogRetentionDays.Reason").Text);

            window.Close();
            return result;
        });

        await Assert.That(savingBefore).IsTrue();
        await Assert.That(savingAfter).IsFalse();
        await Assert.That(reason).IsEqualTo("Log retention: enter a whole number");
    }
}