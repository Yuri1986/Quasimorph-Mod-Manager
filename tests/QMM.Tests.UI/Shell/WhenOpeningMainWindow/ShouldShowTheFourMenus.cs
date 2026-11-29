using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.LogicalTree;

using QMM.App.Lifetime.Abstractions;
using QMM.App.Shell.ViewModels;
using QMM.App.Shell.Views;
using QMM.Tests.Common.Headless.Services;

namespace QMM.Tests.UI.Shell.WhenOpeningMainWindow;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowTheFourMenus(HeadlessSession session)
{
    [Test]
    public async Task InTheMainMenu()
    {
        var headers = await session.Dispatch(() =>
        {
            var window = new MainWindow { DataContext = new MainWindowViewModel(new NoOpLifetime()) };
            window.Show();

            var menu = window.GetLogicalDescendants()
                .OfType<Menu>()
                .Single(m => AutomationProperties.GetAutomationId(m) == "MainMenu");
            var result = menu.Items.OfType<MenuItem>()
                .Select(item => AutomationProperties.GetAutomationId(item) ?? string.Empty)
                .ToList();

            window.Close();
            return result;
        });

        await Assert.That(headers).IsEquivalentTo(["Menu.File", "Menu.Mods", "Menu.Game", "Menu.Help"]);
    }

    private sealed class NoOpLifetime : IApplicationLifetimeService
    {
        public void Shutdown(int exitCode = 0)
        {
        }
    }
}