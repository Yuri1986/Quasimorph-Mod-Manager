using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;

namespace QMM.Tests.Unit.Dialogs.WhenCreatingMessageDialog;

public class ForOneButton
{
    [Test]
    public async Task MakesItTheDefaultButNotTheCancelButton()
    {
        var button = new MessageDialogViewModel(DialogKind.Information, "Title", "Message", ["OK"]).Buttons.Single();

        await Assert.That(button.IsDefault).IsTrue();
        await Assert.That(button.IsCancel).IsFalse();
    }

    [Test]
    public async Task RefusesNoButtons()
    {
        await Assert.That(() => new MessageDialogViewModel(DialogKind.Information, "Title", "Message", []))
            .Throws<ArgumentException>();
    }
}