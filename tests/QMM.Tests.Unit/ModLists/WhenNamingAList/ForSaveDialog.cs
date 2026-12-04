using QMM.App.ModLists.ViewModels;

namespace QMM.Tests.Unit.ModLists.WhenNamingAList;

public class ForSaveDialog
{
    [Test]
    [Arguments("", "Type a name for the list.")]
    [Arguments("  default ", "A list with this name already exists.")]
    public async Task AnUnusableName_IsExplained_AndCantBeSaved(string name, string error)
    {
        var dialog = new SaveModListViewModel(["Default"], name);

        await Assert.That(dialog.Error).IsEqualTo(error);
        await Assert.That(dialog.SaveCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task AFreeName_SavesTrimmed()
    {
        var dialog = new SaveModListViewModel(["Default"], " Minimal ");

        dialog.SaveCommand.Execute(null);

        await Assert.That(dialog.Result).IsEqualTo("Minimal");
    }
}