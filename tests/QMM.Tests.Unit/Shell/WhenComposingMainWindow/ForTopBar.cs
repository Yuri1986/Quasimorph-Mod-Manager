using QMM.App.Shell.ViewModels;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Shell.WhenComposingMainWindow;

/// <summary>
/// The main window takes the top bar as one object, which holds the Mod list ▾ and the menus.
/// </summary>
public class ForTopBar
{
    [Test]
    public async Task TheTopBar_HoldsTheModListMenuAndTheMenus()
    {
        var viewModel = new MainWindowViewModelBuilder().Build();
        var topBar = viewModel.TopBar;

        await Assert.That(topBar.ModLists.CurrentName).IsEqualTo("Default");
        await Assert.That(topBar.ModsMenu.CleanUpModListCommand).IsSameReferenceAs(viewModel.Library.CleanUpCommand);
        await Assert.That(new object[] { topBar.FileMenu, topBar.ModsMenu, topBar.GameMenu, topBar.HelpMenu }).HasDistinctItems();
    }

    [Test]
    public async Task EveryPart_IsRequired()
    {
        var parts = new MainWindowViewModelBuilder().Build().TopBar;

        await Assert.That(() => new TopBarViewModel(null!, parts.ModsMenu, parts.GameMenu, parts.HelpMenu, parts.ModLists))
            .Throws<ArgumentNullException>();
        await Assert.That(() => new TopBarViewModel(parts.FileMenu, parts.ModsMenu, parts.GameMenu, parts.HelpMenu, null!))
            .Throws<ArgumentNullException>();
    }
}