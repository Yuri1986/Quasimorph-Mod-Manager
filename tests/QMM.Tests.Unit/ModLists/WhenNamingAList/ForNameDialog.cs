using QMM.App.ModLists.Models;
using QMM.App.ModLists.ViewModels;

namespace QMM.Tests.Unit.ModLists.WhenNamingAList;

public class ForNameDialog
{
    private static readonly ModListNamePrompt Prompt = new("Title", "Heading", "Explanation", "OK");

    [Test]
    [Arguments("", "Type a name for the list.")]
    [Arguments("  default ", "A list with this name already exists.")]
    public async Task AnUnusableName_IsExplained_AndCantBeSaved(string name, string error)
    {
        var dialog = new ModListNameViewModel(Prompt, ["Default"], name);

        await Assert.That(dialog.Error).IsEqualTo(error);
        await Assert.That(dialog.ConfirmCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task AFreeName_SavesTrimmed()
    {
        var dialog = new ModListNameViewModel(Prompt, ["Default"], " Minimal ");

        dialog.ConfirmCommand.Execute(null);

        await Assert.That(dialog.Result).IsEqualTo("Minimal");
    }
}