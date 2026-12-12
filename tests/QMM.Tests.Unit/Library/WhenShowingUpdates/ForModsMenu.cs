namespace QMM.Tests.Unit.Library.WhenShowingUpdates;

/// <summary>
/// The Mods menu's update items run the update commands.
/// </summary>
public class ForModsMenu : LibraryViewModelTestBase
{
    [Test]
    public async Task TheModsMenuItems_RunTheUpdateCommands()
    {
        var viewModel = Builder.Build();

        viewModel.TopBar.ModsMenu.CheckForModUpdatesCommand.Execute(null);
        viewModel.TopBar.ModsMenu.UpdateAllCommand.Execute(null);
        viewModel.TopBar.ModsMenu.SyncAllUnknownCommand.Execute(null);

        await Assert.That(Builder.ModUpdateWorkflow.Calls).IsEquivalentTo(["Check", "UpdateAll", "SyncAllUnknown"]);
    }
}