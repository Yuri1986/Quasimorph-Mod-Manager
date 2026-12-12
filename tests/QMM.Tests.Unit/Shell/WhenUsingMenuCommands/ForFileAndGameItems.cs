using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Shell.WhenUsingMenuCommands;

public class ForFileAndGameItems
{
    [Test]
    public async Task FileSettings_OpensTheSettingsWindow()
    {
        var builder = new MainWindowViewModelBuilder();

        builder.Build().TopBar.FileMenu.OpenSettingsCommand.Execute(null);

        await Assert.That(builder.SettingsWindow.OpenCount).IsEqualTo(1);
    }

    [Test]
    public async Task GameItems_RunTheGameActions()
    {
        var builder = new MainWindowViewModelBuilder();
        var game = builder.Build().TopBar.GameMenu;

        game.OpenModsFolderCommand.Execute(null);
        game.OpenGameDataFolderCommand.Execute(null);

        await Assert.That(builder.Game.Calls)
            .IsEquivalentTo(["OpenModsFolderAsync", "OpenGameDataFolderAsync"]);
    }
}