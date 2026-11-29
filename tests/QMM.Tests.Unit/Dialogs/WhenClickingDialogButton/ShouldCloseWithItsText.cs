using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;

namespace QMM.Tests.Unit.Dialogs.WhenClickingDialogButton;

public class ShouldCloseWithItsText
{
    [Test]
    public async Task AndRaiseCloseRequestedOnce()
    {
        var dialog = new MessageDialogViewModel(DialogKind.Question, "Remove", "Remove the mod?", ["Remove", "Cancel"]);
        var closeRequests = 0;
        dialog.CloseRequested += (_, _) => closeRequests++;

        dialog.Buttons[0].Command.Execute(null);

        await Assert.That(dialog.Result).IsEqualTo("Remove");
        await Assert.That(closeRequests).IsEqualTo(1);
    }

    [Test]
    public async Task HasNoResultBeforeAClick()
    {
        var dialog = new MessageDialogViewModel(DialogKind.Question, "Remove", "Remove the mod?", ["Remove", "Cancel"]);

        await Assert.That(dialog.Result).IsNull();
    }
}