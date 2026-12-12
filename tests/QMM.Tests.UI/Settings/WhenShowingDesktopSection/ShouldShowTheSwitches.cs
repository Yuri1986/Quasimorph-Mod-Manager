using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;

using QMM.App.Settings.Models;
using QMM.App.Settings.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.UI.Settings.WhenShowingDesktopSection;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public sealed class ShouldShowTheSwitches : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    private readonly HeadlessSession _session;

    public ShouldShowTheSwitches(HeadlessSession session)
    {
        _session = session;
    }

    public void Dispose() => _fixture.Dispose();

    private static CheckBox? FindCheckBox(Window window, string automationId) =>
        window.GetVisualDescendants().OfType<CheckBox>()
            .SingleOrDefault(c => AutomationProperties.GetAutomationId(c) == automationId && c.IsEffectivelyVisible);

    [Test]
    public async Task OnlyInTheDesktopSection_AndTickingOneCountsAsAChange()
    {
        _fixture.Desktop.IsAvailable = true;
        var viewModel = _fixture.CreateSettingsWindow();
        await viewModel.LoadAsync();

        var (onGame, onDesktop, changes) = await _session.Dispatch(() =>
        {
            var window = new Window { Content = new SettingsWindowView { DataContext = viewModel } };
            window.Show();
            window.UpdateLayout();
            var game = FindCheckBox(window, "Desktop.MenuEntry") is not null;

            viewModel.Sections.Single(section => section.Id == SettingsSectionId.Desktop).PickCommand.Execute(null);
            window.UpdateLayout();
            var menu = FindCheckBox(window, "Desktop.MenuEntry");
            var desktop = FindCheckBox(window, "Desktop.DesktopShortcut") is not null && menu is not null;
            menu!.IsChecked = true;
            var result = (game, desktop, viewModel.ChangeCount);
            window.Close();
            return result;
        });

        await Assert.That(onGame).IsFalse();
        await Assert.That(onDesktop).IsTrue();
        await Assert.That(changes).IsEqualTo(1);
    }
}