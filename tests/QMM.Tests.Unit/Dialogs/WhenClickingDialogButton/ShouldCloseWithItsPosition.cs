using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;

namespace QMM.Tests.Unit.Dialogs.WhenClickingDialogButton;

public class ShouldCloseWithItsPosition
{
    [Test]
    public async Task AndRaiseCloseRequestedOnce()
    {
        var dialog = new MessageDialogViewModel(DialogKind.Question, "Remove", "Remove the mod?", ["Remove", "Cancel"]);
        var closeRequests = 0;
        dialog.CloseRequested += (_, _) => closeRequests++;

        dialog.Buttons[1].Command.Execute(null);

        await Assert.That(dialog.Result).IsEqualTo(1);
        await Assert.That(closeRequests).IsEqualTo(1);
    }

    [Test]
    public async Task EvenWhenTwoButtonsShareATextReturnsTheClickedOne()
    {
        var dialog = new MessageDialogViewModel(DialogKind.Question, "Pick", "Pick one", ["Same", "Same", "Cancel"]);

        dialog.Buttons[1].Command.Execute(null);

        await Assert.That(dialog.Result).IsEqualTo(1);
    }

    [Test]
    public async Task HasNoResultBeforeAClick()
    {
        var dialog = new MessageDialogViewModel(DialogKind.Question, "Remove", "Remove the mod?", ["Remove", "Cancel"]);

        await Assert.That(dialog.Result).IsNull();
    }
}