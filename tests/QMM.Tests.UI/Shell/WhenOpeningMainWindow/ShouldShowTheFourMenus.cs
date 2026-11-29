using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.LogicalTree;

using QMM.App.Shell.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Shell.WhenOpeningMainWindow;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowTheFourMenus(HeadlessSession session)
{
    [Test]
    public async Task InTheMainMenu()
    {
        var headers = await session.Dispatch(() =>
        {
            var window = new MainWindow { DataContext = new MainWindowViewModelBuilder().Build() };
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
}