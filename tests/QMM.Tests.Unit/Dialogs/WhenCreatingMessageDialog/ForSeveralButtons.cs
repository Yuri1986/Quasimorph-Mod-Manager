using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;

namespace QMM.Tests.Unit.Dialogs.WhenCreatingMessageDialog;

public class ForSeveralButtons
{
    private static MessageDialogViewModel Dialog() =>
        new(DialogKind.Error, "Setup incomplete", "Game data folder: not set", ["Open settings", "Close"]);

    [Test]
    public async Task MakesTheFirstTheDefaultAndTheLastTheCancelButton()
    {
        var buttons = Dialog().Buttons;

        await Assert.That(buttons.Select(b => (b.Text, b.IsDefault, b.IsCancel)))
            .IsEquivalentTo([("Open settings", true, false), ("Close", false, true)]);
    }

    [Test]
    public async Task GivesEachButtonAnAutomationId()
    {
        var ids = Dialog().Buttons.Select(b => b.AutomationId);

        await Assert.That(ids).IsEquivalentTo(["Dialog.Button1", "Dialog.Button2"]);
    }

    [Test]
    public async Task ShowsTheIconOfItsKind()
    {
        var dialog = Dialog();

        await Assert.That(dialog.IsError).IsTrue();
        await Assert.That(dialog.IsInformation).IsFalse();
        await Assert.That(dialog.IsQuestion).IsFalse();
    }
}